using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wallet.Data;
using Wallet.Dtos;
using Wallet.Entities;
using Wallet.Exceptions;

namespace Wallet.Services;

public sealed class TransferService(WalletDbContext db, IPinService pinService) : ITransferService
{
    private const string TransferReferencePrefix = "TRF-";
    private const string IdempotencyKeyIndexName = "IX_transactions_idempotency_key";
    private const string UniqueViolationSqlState = "23505";

    public async Task<TransferResponse> TransferAsync(
        int senderUserId,
        TransferRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var existingResult = await GetExistingResultAsync(
            senderUserId,
            request.Amount,
            request.AccountNumber,
            idempotencyKey,
            cancellationToken);
        if (existingResult is not null)
        {
            return existingResult;
        }

        var senderInfo = await db.Accounts
            .AsNoTracking()
            .Where(account => account.Type == AccountType.User && account.UserId == senderUserId)
            .Select(account => new { account.Id })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new AccountNotFoundException();

        var recipientInfo = await db.Accounts
            .AsNoTracking()
            .Where(account =>
                account.Type == AccountType.User && account.AccountNumber == request.AccountNumber)
            .Select(account => new
            {
                account.Id,
                account.AccountNumber,
                RecipientName = account.User!.Username
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new AccountNotFoundException();

        if (senderInfo.Id == recipientInfo.Id)
        {
            throw new SelfTransferException();
        }

        await pinService.VerifyPinAsync(senderUserId, request.Pin, cancellationToken);

        await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var accountIds = new[] { senderInfo.Id, recipientInfo.Id };
        // Lock accounts in ascending ID order so opposite-direction transfers acquire locks consistently.
        var lockedAccounts = await db.Accounts
            .FromSqlInterpolated(
                $"SELECT * FROM accounts WHERE id = ANY({accountIds}) ORDER BY id FOR UPDATE")
            .ToListAsync(cancellationToken);

        var senderAccount = lockedAccounts.SingleOrDefault(account => account.Id == senderInfo.Id)
            ?? throw new AccountNotFoundException();
        var recipientAccount = lockedAccounts.SingleOrDefault(account => account.Id == recipientInfo.Id)
            ?? throw new AccountNotFoundException();

        existingResult = await GetExistingResultAsync(
            senderUserId,
            request.Amount,
            request.AccountNumber,
            idempotencyKey,
            cancellationToken);
        if (existingResult is not null)
        {
            await dbTransaction.CommitAsync(cancellationToken);
            return existingResult;
        }

        if (senderAccount.Balance < request.Amount)
        {
            throw new InsufficientFundsException();
        }

        var newSenderBalance = senderAccount.Balance - request.Amount;
        var newRecipientBalance = recipientAccount.Balance + request.Amount;
        var transaction = new Transaction
        {
            Reference = $"{TransferReferencePrefix}{Guid.NewGuid():N}",
            IdempotencyKey = idempotencyKey,
            Type = TransactionType.Transfer,
            Status = TransactionStatus.Success,
            Amount = request.Amount,
            Narration = request.Narration
        };
        var senderDebit = new LedgerEntry
        {
            Transaction = transaction,
            Account = senderAccount,
            Direction = Direction.Debit,
            Amount = request.Amount,
            BalanceAfter = newSenderBalance
        };
        var recipientCredit = new LedgerEntry
        {
            Transaction = transaction,
            Account = recipientAccount,
            Direction = Direction.Credit,
            Amount = request.Amount,
            BalanceAfter = newRecipientBalance
        };

        senderAccount.Balance = newSenderBalance;
        recipientAccount.Balance = newRecipientBalance;
        db.Transactions.Add(transaction);
        db.LedgerEntries.AddRange(senderDebit, recipientCredit);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsIdempotencyKeyViolation(exception))
        {
            await dbTransaction.RollbackAsync(cancellationToken);

            db.Entry(senderAccount).State = EntityState.Detached;
            db.Entry(recipientAccount).State = EntityState.Detached;
            db.Entry(transaction).State = EntityState.Detached;
            db.Entry(senderDebit).State = EntityState.Detached;
            db.Entry(recipientCredit).State = EntityState.Detached;

            return await GetExistingResultAsync(
                       senderUserId,
                       request.Amount,
                       request.AccountNumber,
                       idempotencyKey,
                       cancellationToken)
                   ?? throw new IdempotencyKeyConflictException();
        }

        return CreateResponse(
            transaction,
            recipientInfo.RecipientName,
            recipientInfo.AccountNumber,
            newSenderBalance);
    }

    private async Task<TransferResponse?> GetExistingResultAsync(
        int senderUserId,
        long amount,
        string recipientAccountNumber,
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

        var senderBalanceAfter = await db.LedgerEntries
            .AsNoTracking()
            .Where(entry =>
                entry.TransactionId == existingTransaction.Id
                && entry.Direction == Direction.Debit
                && entry.Amount == amount
                && entry.Account.Type == AccountType.User
                && entry.Account.UserId == senderUserId)
            .Select(entry => (long?)entry.BalanceAfter)
            .FirstOrDefaultAsync(cancellationToken);
        var recipient = await db.LedgerEntries
            .AsNoTracking()
            .Where(entry =>
                entry.TransactionId == existingTransaction.Id
                && entry.Direction == Direction.Credit
                && entry.Amount == amount
                && entry.Account.Type == AccountType.User
                && entry.Account.AccountNumber == recipientAccountNumber)
            .Select(entry => new
            {
                entry.Account.AccountNumber,
                RecipientName = entry.Account.User!.Username
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (existingTransaction.Type != TransactionType.Transfer
            || existingTransaction.Amount != amount
            || senderBalanceAfter is null
            || recipient is null)
        {
            throw new IdempotencyKeyConflictException();
        }

        return CreateResponse(
            existingTransaction,
            recipient.RecipientName,
            recipient.AccountNumber,
            senderBalanceAfter.Value);
    }

    private static TransferResponse CreateResponse(
        Transaction transaction,
        string recipientName,
        string recipientAccountNumber,
        long newBalance)
    {
        var createdAtUtc = DateTime.SpecifyKind(transaction.CreatedAt, DateTimeKind.Utc);
        return new TransferResponse(
            transaction.Reference,
            transaction.Amount,
            recipientName,
            recipientAccountNumber,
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
