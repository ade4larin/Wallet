using Microsoft.EntityFrameworkCore;
using Wallet.Data;
using Wallet.Dtos;
using Wallet.Entities;
using Wallet.Exceptions;
using Xunit.Abstractions;

namespace Wallet.Tests.Tests.Concurrency;

[Collection(DatabaseCollection.Name)]
public sealed class TransferTests : IAsyncLifetime
{
    private const long TransferAmount = 50_000;

    private readonly DatabaseFixture fixture;
    private readonly ITestOutputHelper output;
    private int firstFailureLogged;

    public TransferTests(DatabaseFixture fixture, ITestOutputHelper output)
    {
        this.fixture = fixture;
        this.output = output;
    }

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Transfers_100Concurrent_NeverOverdraw()
    {
        TestAccount sender;
        TestAccount recipient;
        await using (var db = fixture.CreateContext())
        {
            sender = await TestData.CreateUserWithAccountAsync(db, "sender", "1000000001", 1_000_000);
            recipient = await TestData.CreateUserWithAccountAsync(db, "recipient", "1000000002", 0);
        }

        var attempts = await Task.WhenAll(Enumerable.Range(0, 100).Select(index =>
            RunTransferAsync(
                sender.UserId,
                recipient.AccountNumber,
                TransferAmount,
                $"concurrent-{index}",
                "1234")));

        Assert.Equal(20, attempts.Count(attempt => attempt.Exception is null));
        Assert.Equal(80, attempts.Count(attempt => attempt.Exception is InsufficientFundsException));
        Assert.All(
            attempts.Where(attempt => attempt.Exception is not null
                && attempt.Exception is not InsufficientFundsException),
            attempt => Assert.Fail($"Unexpected transfer failure: {attempt.Exception}"));

        await using var resultDb = fixture.CreateContext();
        var balances = await resultDb.Accounts
            .Where(account => account.Type == AccountType.User)
            .Select(account => new { account.AccountNumber, account.Balance })
            .ToListAsync();
        Assert.Equal(0, balances.Single(account => account.AccountNumber == sender.AccountNumber).Balance);
        Assert.Equal(1_000_000, balances.Single(account => account.AccountNumber == recipient.AccountNumber).Balance);
        Assert.All(balances, account => Assert.True(account.Balance >= 0));
    }

    [Fact]
    public async Task SameIdempotencyKey_SentTenTimesConcurrently_CreatesOneTransaction()
    {
        const string idempotencyKey = "same-key-ten-times";
        const long amount = 50_000;
        TestAccount sender;
        TestAccount recipient;
        await using (var db = fixture.CreateContext())
        {
            sender = await TestData.CreateUserWithAccountAsync(db, "samekeysender", "1000000011", 200_000);
            recipient = await TestData.CreateUserWithAccountAsync(db, "samekeyrecipient", "1000000012", 0);
        }

        var attempts = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            RunTransferAsync(
                sender.UserId,
                recipient.AccountNumber,
                amount,
                idempotencyKey,
                "1234")));

        Assert.All(attempts, attempt => Assert.Null(attempt.Exception));
        var references = attempts
            .Select(attempt => Assert.IsType<TransferResponse>(attempt.Response).Reference)
            .Distinct();
        Assert.Single(references);

        await using var resultDb = fixture.CreateContext();
        Assert.Equal(
            1,
            await resultDb.Transactions.CountAsync(
                transaction => transaction.IdempotencyKey == idempotencyKey));
        var transactionId = await resultDb.Transactions
            .Where(transaction => transaction.IdempotencyKey == idempotencyKey)
            .Select(transaction => transaction.Id)
            .SingleAsync();
        Assert.Equal(
            1,
            await resultDb.LedgerEntries.CountAsync(entry =>
                entry.TransactionId == transactionId && entry.Direction == Direction.Debit));
        Assert.Equal(
            1,
            await resultDb.LedgerEntries.CountAsync(entry =>
                entry.TransactionId == transactionId && entry.Direction == Direction.Credit));

        var balances = await resultDb.Accounts
            .Where(account => account.Type == AccountType.User)
            .ToDictionaryAsync(account => account.AccountNumber, account => account.Balance);
        Assert.Equal(150_000, balances[sender.AccountNumber]);
        Assert.Equal(50_000, balances[recipient.AccountNumber]);
    }

    [Fact]
    public async Task OpposingTransfers_AtTheSameTime_DoNotDeadlock()
    {
        const long amount = 5_000;
        const long startingBalance = 1_000_000;
        TestAccount accountA;
        TestAccount accountB;
        await using (var db = fixture.CreateContext())
        {
            accountA = await TestData.CreateUserWithAccountAsync(db, "opposinga", "1000000021", startingBalance);
            accountB = await TestData.CreateUserWithAccountAsync(db, "opposingb", "1000000022", startingBalance);
        }

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var calls = Enumerable.Range(0, 50)
            .Select(index => RunTransferAsync(
                accountA.UserId,
                accountB.AccountNumber,
                amount,
                $"a-to-b-{index}",
                "1234",
                cancellation.Token))
            .Concat(Enumerable.Range(0, 50)
                .Select(index => RunTransferAsync(
                    accountB.UserId,
                    accountA.AccountNumber,
                    amount,
                    $"b-to-a-{index}",
                    "1234",
                    cancellation.Token)));

        var attempts = await Task.WhenAll(calls).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.All(attempts, attempt => Assert.Null(attempt.Exception));

        await using var resultDb = fixture.CreateContext();
        var balances = await resultDb.Accounts
            .Where(account => account.Type == AccountType.User)
            .ToDictionaryAsync(account => account.AccountNumber, account => account.Balance);
        Assert.Equal(startingBalance, balances[accountA.AccountNumber]);
        Assert.Equal(startingBalance, balances[accountB.AccountNumber]);
    }

    [Fact]
    public async Task TotalMoney_AfterMixedOperations_IsUnchanged()
    {
        TestAccount sender;
        TestAccount recipient;
        TestAccount poorUser;
        await using (var db = fixture.CreateContext())
        {
            sender = await TestData.CreateUserWithAccountAsync(db, "mixedsender", "1000000031", 20_000);
            recipient = await TestData.CreateUserWithAccountAsync(db, "mixedrecipient", "1000000032", 0);
            poorUser = await TestData.CreateUserWithAccountAsync(db, "mixedpoor", "1000000033", 0);
        }

        long startingTotal;
        await using (var db = fixture.CreateContext())
        {
            startingTotal = await db.Accounts.SumAsync(account => account.Balance);
        }

        await using (var db = fixture.CreateContext())
        {
            await TestData.CreateWalletService(db)
                .FundAsync(sender.UserId, 5_000, "mixed-funding", CancellationToken.None);
        }

        var successfulTransfer = await RunTransferAsync(
            sender.UserId,
            recipient.AccountNumber,
            5_000,
            "mixed-success",
            "1234");
        Assert.Null(successfulTransfer.Exception);

        var insufficientTransfer = await RunTransferAsync(
            poorUser.UserId,
            recipient.AccountNumber,
            5_000,
            "mixed-insufficient",
            "1234");
        Assert.IsType<InsufficientFundsException>(insufficientTransfer.Exception);

        for (var attempt = 0; attempt < 4; attempt++)
        {
            var wrongPinTransfer = await RunTransferAsync(
                sender.UserId,
                recipient.AccountNumber,
                5_000,
                $"mixed-wrong-pin-{attempt}",
                "9999");
            Assert.IsType<InvalidPinException>(wrongPinTransfer.Exception);
        }

        var selfTransfer = await RunTransferAsync(
            sender.UserId,
            sender.AccountNumber,
            5_000,
            "mixed-self",
            "1234");
        Assert.IsType<SelfTransferException>(selfTransfer.Exception);

        await using var resultDb = fixture.CreateContext();
        var accounts = resultDb.Accounts.AsNoTracking();
        var totalBalance = await accounts.SumAsync(account => account.Balance);
        var debitTotal = await resultDb.LedgerEntries
            .Where(entry => entry.Direction == Direction.Debit)
            .SumAsync(entry => entry.Amount);
        var creditTotal = await resultDb.LedgerEntries
            .Where(entry => entry.Direction == Direction.Credit)
            .SumAsync(entry => entry.Amount);

        Assert.Equal(startingTotal, totalBalance);
        Assert.Equal(debitTotal, creditTotal);
    }

    private async Task<TransferAttempt> RunTransferAsync(
        int senderUserId,
        string recipientAccountNumber,
        long amount,
        string idempotencyKey,
        string pin,
        CancellationToken cancellationToken = default)
    {
        await using var db = fixture.CreateContext();
        try
        {
            var response = await TestData.CreateTransferService(db).TransferAsync(
                senderUserId,
                new TransferRequest
                {
                    AccountNumber = recipientAccountNumber,
                    Amount = amount,
                    Pin = pin
                },
                idempotencyKey,
                cancellationToken);
            return new TransferAttempt(response, null);
        }
        catch (Exception exception)
        {
            if (Interlocked.Exchange(ref firstFailureLogged, 1) == 0)
            {
                output.WriteLine($"First transfer failure type: {exception.GetType().FullName}");
                output.WriteLine($"Message: {exception.Message}");
                if (exception.InnerException is not null)
                {
                    output.WriteLine($"Inner exception message: {exception.InnerException.Message}");
                }
            }

            return new TransferAttempt(null, exception);
        }
    }

    private sealed record TransferAttempt(TransferResponse? Response, Exception? Exception);
}
