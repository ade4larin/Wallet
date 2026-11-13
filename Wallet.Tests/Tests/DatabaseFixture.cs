using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Wallet.Data;
using Wallet.Entities;

namespace Wallet.Tests.Tests;

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Wallet test database";
}

public sealed class DatabaseFixture : IAsyncLifetime
{
    private const string ExpectedDatabaseName = "wallet_test";
    private const string SystemAccountNumber = "0000000000";
    public const long SystemStartingBalance = 100_000_000_000;

    private readonly string connectionString;
    private readonly DbContextOptions<WalletDbContext> options;

    public DatabaseFixture()
    {
        // The concurrency tests start 100 tasks at once. By default the thread pool adds
        // threads slowly, so tasks sit waiting while database locks stay held.
        ThreadPool.SetMinThreads(200, 200);

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<DatabaseFixture>()
            .Build();
        connectionString = configuration.GetConnectionString("Test")
            ?? throw new InvalidOperationException(
                "Set ConnectionStrings:Test in Wallet.Tests user secrets.");

        var connection = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(connection.Database, ExpectedDatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Integration tests require a database named '{ExpectedDatabaseName}'.");
        }

        options = new DbContextOptionsBuilder<WalletDbContext>()
            .UseNpgsql(connectionString)
            .Options;
    }

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public WalletDbContext CreateContext() => new(options);

    public async Task ResetAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            """
            TRUNCATE TABLE
                "ledger_entries",
                "transactions",
                "password_reset_tokens",
                "accounts",
                "users"
            RESTART IDENTITY CASCADE;
            """);

        db.Accounts.Add(new Account
        {
            UserId = null,
            AccountNumber = SystemAccountNumber,
            Type = AccountType.System,
            Balance = SystemStartingBalance
        });
        await db.SaveChangesAsync();
    }
}