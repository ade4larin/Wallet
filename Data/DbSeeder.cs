using Microsoft.EntityFrameworkCore;
using Wallet.Entities;

namespace Wallet.Data;

public static class DbSeeder
{
    private const string SystemAccountNumber = "0000000000";
    private const long StartingBalance = 100_000_000_000;

    public static async Task SeedAsync(WalletDbContext db)
    {
        // Avoid creating another system float account on subsequent startups.
        if (await db.Accounts.AnyAsync(account => account.Type == AccountType.System))
        {
            return;
        }

        db.Accounts.Add(new Account
        {
            UserId = null,
            AccountNumber = SystemAccountNumber,
            Type = AccountType.System,
            Balance = StartingBalance
        });

        await db.SaveChangesAsync();
    }
}
