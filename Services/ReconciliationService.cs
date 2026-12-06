using Microsoft.EntityFrameworkCore;
using Wallet.Data;
using Wallet.Entities;

namespace Wallet.Services;

public sealed class ReconciliationService(WalletDbContext db) : IReconciliationService
{
    public async Task<ReconciliationReport> RunAsync(CancellationToken cancellationToken)
    {
        var problems = new List<string>();

        // 1. Every transaction must have debits == credits.
        var transactionTotals = await db.LedgerEntries
            .AsNoTracking()
            .GroupBy(entry => entry.TransactionId)
            .Select(group => new
            {
                TransactionId = group.Key,
                Debits = group.Sum(entry => entry.Direction == Direction.Debit ? entry.Amount : 0L),
                Credits = group.Sum(entry => entry.Direction == Direction.Credit ? entry.Amount : 0L)
            })
            .ToDictionaryAsync(totals => totals.TransactionId, cancellationToken);

        var transactions = await db.Transactions
            .AsNoTracking()
            .Select(transaction => new { transaction.Id, transaction.Reference })
            .ToListAsync(cancellationToken);

        foreach (var transaction in transactions)
        {
            transactionTotals.TryGetValue(transaction.Id, out var totals);
            var debits = totals?.Debits ?? 0L;
            var credits = totals?.Credits ?? 0L;

            if (totals is null || debits != credits)
            {
                problems.Add(
                    $"Transaction {transaction.Reference} is unbalanced: debits={debits}, credits={credits}.");
            }
        }

        // 2. Every account balance must match its ledger history.
        var accountTotals = await db.LedgerEntries
            .AsNoTracking()
            .GroupBy(entry => entry.AccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                Credits = group.Sum(entry => entry.Direction == Direction.Credit ? entry.Amount : 0L),
                Debits = group.Sum(entry => entry.Direction == Direction.Debit ? entry.Amount : 0L)
            })
            .ToDictionaryAsync(totals => totals.AccountId, cancellationToken);

        var accounts = await db.Accounts
            .AsNoTracking()
            .Select(account => new { account.Id, account.Type, account.Balance })
            .ToListAsync(cancellationToken);

        foreach (var account in accounts)
        {
            accountTotals.TryGetValue(account.Id, out var totals);

            var expectedBalance =
                (account.Type == AccountType.System ? WalletLimits.SystemFloatStartingBalanceKobo : 0L)
                + (totals?.Credits ?? 0L)
                - (totals?.Debits ?? 0L);

            if (account.Balance != expectedBalance)
            {
                problems.Add(
                    $"Account {account.Id} balance mismatch: expected={expectedBalance}, actual={account.Balance}.");
            }
        }

        // 3. Total money in the system must never change.
        var totalBalance = await db.Accounts
            .AsNoTracking()
            .SumAsync(account => (long?)account.Balance, cancellationToken) ?? 0;

        if (totalBalance != WalletLimits.SystemFloatStartingBalanceKobo)
        {
            problems.Add(
                $"Total account balance mismatch: expected={WalletLimits.SystemFloatStartingBalanceKobo}, actual={totalBalance}.");
        }

        // 4. Each account's latest ledger entry must match its current balance.
        var latestEntryIds = await db.LedgerEntries
            .AsNoTracking()
            .GroupBy(entry => entry.AccountId)
            .Select(group => group.Max(entry => entry.Id))
            .ToListAsync(cancellationToken);

        var latestEntries = await db.LedgerEntries
            .AsNoTracking()
            .Where(entry => latestEntryIds.Contains(entry.Id))
            .Select(entry => new { entry.AccountId, entry.BalanceAfter })
            .ToListAsync(cancellationToken);

        var accountBalances = accounts.ToDictionary(account => account.Id, account => account.Balance);

        foreach (var entry in latestEntries)
        {
            if (accountBalances.TryGetValue(entry.AccountId, out var accountBalance)
                && entry.BalanceAfter != accountBalance)
            {
                problems.Add(
                    $"Account {entry.AccountId} latest ledger balance mismatch: entry={entry.BalanceAfter}, account={accountBalance}.");
            }
        }

        return new ReconciliationReport(problems.Count == 0, problems);
    }
}