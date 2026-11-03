using Microsoft.EntityFrameworkCore;
using Wallet.Data;
using Wallet.Dtos;
using Wallet.Entities;
using Wallet.Exceptions;

namespace Wallet.Services;

public sealed class HistoryService(WalletDbContext db) : IHistoryService
{
    public async Task<PagedResponse<TransactionHistoryItem>> GetHistoryAsync(
        int userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var accountId = await db.Accounts
            .AsNoTracking()
            .Where(account => account.Type == AccountType.User && account.UserId == userId)
            .Select(account => (int?)account.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new AccountNotFoundException();

        var userEntries = db.LedgerEntries
            .AsNoTracking()
            .Where(entry => entry.AccountId == accountId);
        var totalCount = await userEntries.CountAsync(cancellationToken);

        var pageRows = await userEntries
            .OrderByDescending(entry => entry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(entry => new
            {
                entry.Transaction.Reference,
                entry.Transaction.Type,
                entry.Direction,
                entry.Amount,
                entry.BalanceAfter,
                entry.Transaction.Narration,
                entry.Transaction.Status,
                entry.Transaction.CreatedAt,
                CounterpartyName = entry.Transaction.Type == TransactionType.Transfer
                    ? db.LedgerEntries
                        .Where(otherEntry =>
                            otherEntry.TransactionId == entry.TransactionId
                            && otherEntry.AccountId != entry.AccountId
                            && otherEntry.Account.Type == AccountType.User)
                        .Select(otherEntry => otherEntry.Account.User!.Username)
                        .FirstOrDefault()
                    : null,
                CounterpartyAccountNumber = entry.Transaction.Type == TransactionType.Transfer
                    ? db.LedgerEntries
                        .Where(otherEntry =>
                            otherEntry.TransactionId == entry.TransactionId
                            && otherEntry.AccountId != entry.AccountId
                            && otherEntry.Account.Type == AccountType.User)
                        .Select(otherEntry => otherEntry.Account.AccountNumber)
                        .FirstOrDefault()
                    : null
            })
            .ToListAsync(cancellationToken);

        var items = pageRows
            .Select(row => new TransactionHistoryItem(
                row.Reference,
                row.Type,
                row.Direction,
                row.Amount,
                row.BalanceAfter,
                row.Narration,
                row.Status,
                row.CounterpartyName,
                row.CounterpartyAccountNumber,
                new DateTimeOffset(DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc))))
            .ToList();

        return new PagedResponse<TransactionHistoryItem>(items, page, pageSize, totalCount);
    }
}
