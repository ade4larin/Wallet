using Microsoft.EntityFrameworkCore;
using Wallet.Data;
using Wallet.Entities;

namespace Wallet.Services;

public sealed class ReconciliationService(WalletDbContext db) : IReconciliationService
{
    public async Task<ReconciliationReport> RunAsync(CancellationToken cancellationToken)
    {
        var problems = new List<string>();

        var transactionTotals = db.LedgerEntries
            .AsNoTracking()
            .GroupBy(entry => entry.TransactionId)
            .Select(group => new
            {
                TransactionId = group.Key,
                Debits = group.Where(entry => entry.Direction == Direction.Debit)
                    .Sum(entry => (long?)entry.Amount) ?? 0,
                Credits = group.Where(entry => entry.Direction == Direction.Credit)
                    .Sum(entry => (long?)entry.Amount) ?? 0
            });

        var unbalancedTransactions = await (
                from transaction in db.Transactions.AsNoTracking()
                join totals in transactionTotals
                    on transaction.Id equals totals.TransactionId into transactionTotalsGroup
                from totals in transactionTotalsGroup.DefaultIfEmpty()
                where totals == null || totals.Debits != totals.Credits
                select new
                {
                    transaction.Reference,
                    Debits = totals == null ? 0 : totals.Debits,
                    Credits = totals == null ? 0 : totals.Credits
                })
            .ToListAsync(cancellationToken);

        problems.AddRange(unbalancedTransactions.Select(transaction =>
            $"Transaction {transaction.Reference} is unbalanced: debits={transaction.Debits}, credits={transaction.Credits}."));

        var accountTotals = db.LedgerEntries
            .AsNoTracking()
            .GroupBy(entry => entry.AccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                Credits = group.Where(entry => entry.Direction == Direction.Credit)
                    .Sum(entry => (long?)entry.Amount) ?? 0,
                Debits = group.Where(entry => entry.Direction == Direction.Debit)
                    .Sum(entry => (long?)entry.Amount) ?? 0
            });

        var balanceMismatches = await (
                from account in db.Accounts.AsNoTracking()
                join totals in accountTotals on account.Id equals totals.AccountId into accountTotalsGroup
                from totals in accountTotalsGroup.DefaultIfEmpty()
                let expectedBalance =
                    (account.Type == AccountType.System ? DbSeeder.StartingBalance : 0L)
                    + (totals == null ? 0 : totals.Credits)
                    - (totals == null ? 0 : totals.Debits)
                where account.Balance != expectedBalance
                select new
                {
                    account.Id,
                    Expected = expectedBalance,
                    Actual = account.Balance
                })
            .ToListAsync(cancellationToken);

        problems.AddRange(balanceMismatches.Select(account =>
            $"Account {account.Id} balance mismatch: expected={account.Expected}, actual={account.Actual}."));

        var totalBalance = await db.Accounts
            .AsNoTracking()
            .SumAsync(account => (long?)account.Balance, cancellationToken) ?? 0;
        if (totalBalance != DbSeeder.StartingBalance)
        {
            problems.Add(
                $"Total account balance mismatch: expected={DbSeeder.StartingBalance}, actual={totalBalance}.");
        }

        var latestEntryIds = db.LedgerEntries
            .AsNoTracking()
            .GroupBy(entry => entry.AccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                LatestEntryId = group.Max(entry => entry.Id)
            });

        var latestEntryBalanceMismatches = await (
                from latest in latestEntryIds
                join entry in db.LedgerEntries.AsNoTracking()
                    on latest.LatestEntryId equals entry.Id
                join account in db.Accounts.AsNoTracking()
                    on latest.AccountId equals account.Id
                where entry.BalanceAfter != account.Balance
                select new
                {
                    account.Id,
                    EntryBalance = entry.BalanceAfter,
                    AccountBalance = account.Balance
                })
            .ToListAsync(cancellationToken);

        problems.AddRange(latestEntryBalanceMismatches.Select(account =>
            $"Account {account.Id} latest ledger balance mismatch: entry={account.EntryBalance}, account={account.AccountBalance}."));

        return new ReconciliationReport(problems.Count == 0, problems);
    }
}
