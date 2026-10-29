using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wallet.Data;
using Wallet.Dtos;
using Wallet.Entities;
using Wallet.Exceptions;

namespace Wallet.Services;

public sealed class WalletService(WalletDbContext db) : IWalletService
{
    private const string FundingReferencePrefix = "FUND-";
    private const string FundingNarration = "Wallet funding";
    private const string IdempotencyKeyIndexName = "IX_transactions_idempotency_key";
    private const string UniqueViolationSqlState = "23505";

    public async Task<FundResponse> FundAsync(
        int userId,
        long amount,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var existingResult = await GetExistingResultAsync(
            userId,
            amount,
            idempotencyKey,
            cancellationToken);
        if (existingResult is not null)
        {
            await dbTransaction.CommitAsync(cancellationToken);
            return existingResult;
        }

        var accountInfo = await db.Accounts
            .AsNoTracking()
            .Where(account => account.Type == AccountType.User && account.UserId == userId)
            .Select(account => new { account.Id })
            .FirstOrDefaultAsync(cancellationToken);
        if (accountInfo is null)
        {
            throw new AccountNotFoundException();
        }

        var systemAccountInfo = await db.Accounts
            .AsNoTracking()
            .Where(account => account.Type == AccountType.System)
            .Select(account => new { account.Id })
            .SingleAsync(cancellationToken);

        var accountIds = new[] { accountInfo.Id, systemAccountInfo.Id };
        // Lock in ascending ID order so concurrent funding operations acquire rows consistently.
        var lockedAccounts = await db.Accounts
            .FromSqlInterpolated(
                $"SELECT * FROM accounts WHERE id = ANY({accountIds}) ORDER BY id FOR UPDATE")
            .ToListAsync(cancellationToken);

        var userAccount = lockedAccounts.SingleOrDefault(account => account.Id == accountInfo.Id);
        var systemAccount = lockedAccounts.Single(account => account.Id == systemAccountInfo.Id);
        if (userAccount is null)
        {
            throw new AccountNotFoundException();
        }

        if (systemAccount.Balance < amount)
        {
            throw new InsufficientSystemFundsException();
        }

        var transaction = new Transaction
        {
            Reference = $"{FundingReferencePrefix}{Guid.NewGuid():N}",
            IdempotencyKey = idempotencyKey,
            Type = TransactionType.Funding,
            Status = TransactionStatus.Success,
            Amount = amount,
            Narration = FundingNarration
        };
        var newSystemBalance = systemAccount.Balance - amount;
        var newUserBalance = userAccount.Balance + amount;
        var systemDebit = new LedgerEntry
        {
            Transaction = transaction,
            Account = systemAccount,
            Direction = Direction.Debit,
            Amount = amount,
            BalanceAfter = newSystemBalance
        };
        var userCredit = new LedgerEntry
        {
            Transaction = transaction,
            Account = userAccount,
            Direction = Direction.Credit,
            Amount = amount,
            BalanceAfter = newUserBalance
        };

        systemAccount.Balance = newSystemBalance;
        userAccount.Balance = newUserBalance;
        db.Transactions.Add(transaction);
        db.LedgerEntries.AddRange(systemDebit, userCredit);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsIdempotencyKeyViolation(exception))
        {
            await dbTransaction.RollbackAsync(cancellationToken);

            db.Entry(systemAccount).State = EntityState.Detached;
            db.Entry(userAccount).State = EntityState.Detached;
            db.Entry(transaction).State = EntityState.Detached;
            db.Entry(systemDebit).State = EntityState.Detached;
            db.Entry(userCredit).State = EntityState.Detached;

            return await GetExistingResultAsync(
                       userId,
                       amount,
                       idempotencyKey,
                       cancellationToken)
                   ?? throw new IdempotencyKeyConflictException();
        }

        return CreateResponse(transaction, newUserBalance);
    }

    private async Task<FundResponse?> GetExistingResultAsync(
        int userId,
        long amount,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var existingTransaction = await db.Transactions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                transaction => transaction.IdempotencyKey == idempotencyKey,
                cancellationToken);
        if (existingTransaction is null)
        {
            return null;
        }

        var userAccountBalance = await db.LedgerEntries
            .AsNoTracking()
            .Where(entry =>
                entry.TransactionId == existingTransaction.Id
                && entry.Amount == amount
                && entry.Account.Type == AccountType.User
                && entry.Account.UserId == userId)
            .Select(entry => (long?)entry.BalanceAfter)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingTransaction.Type != TransactionType.Funding
            || existingTransaction.Amount != amount
            || userAccountBalance is null)
        {
            throw new IdempotencyKeyConflictException();
        }

        return CreateResponse(existingTransaction, userAccountBalance.Value);
    }

    private static FundResponse CreateResponse(Transaction transaction, long newBalance)
    {
        var createdAtUtc = DateTime.SpecifyKind(transaction.CreatedAt, DateTimeKind.Utc);
        return new FundResponse(
            transaction.Reference,
            transaction.Amount,
            newBalance,
            new DateTimeOffset(createdAtUtc));
    }

    private static bool IsIdempotencyKeyViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: UniqueViolationSqlState,
            ConstraintName: IdempotencyKeyIndexName
        };
    }
}
