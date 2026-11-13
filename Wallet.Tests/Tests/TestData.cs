using Wallet.Data;
using Wallet.Entities;
using Wallet.Services;

namespace Wallet.Tests.Tests;

public static class TestData
{
    public static async Task<TestAccount> CreateUserWithAccountAsync(
        WalletDbContext db,
        string username,
        string accountNumber,
        long balance)
    {
        // Keep concurrency tests fast; production uses BCrypt's default work factor.
        var user = new User
        {
            Username = username,
            Email = $"{username}@example.test",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("TestPassword123!", 4),
            PinHash = BCrypt.Net.BCrypt.HashPassword("1234", 4)
        };
        var account = new Account
        {
            User = user,
            AccountNumber = accountNumber,
            Type = AccountType.User,
            Balance = balance
        };

        db.Users.Add(user);
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        return new TestAccount(user.Id, account.Id, account.AccountNumber);
    }

    public static TransferService CreateTransferService(WalletDbContext db) =>
        new(db, CreatePinService(db));

    public static PinService CreatePinService(WalletDbContext db) => new(db);

    public static WalletService CreateWalletService(WalletDbContext db) => new(db);
}

public sealed record TestAccount(int UserId, int AccountId, string AccountNumber);
