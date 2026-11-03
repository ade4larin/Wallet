using Microsoft.EntityFrameworkCore;
using Wallet.Data;
using Wallet.Dtos;
using Wallet.Entities;
using Wallet.Exceptions;

namespace Wallet.Services;

public sealed class AccountService(WalletDbContext db) : IAccountService
{
    public async Task<AccountResponse> GetMyAccountAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        var account = await db.Accounts
            .AsNoTracking()
            .Where(account => account.Type == AccountType.User && account.UserId == userId)
            .Select(account => new AccountResponse(
                account.User!.Username,
                account.AccountNumber,
                account.Balance))
            .FirstOrDefaultAsync(cancellationToken);

        return account ?? throw new AccountNotFoundException();
    }

    public async Task<AccountLookupResponse> LookupAsync(
        string accountNumber,
        CancellationToken cancellationToken)
    {
        var account = await db.Accounts
            .AsNoTracking()
            .Where(account =>
                account.Type == AccountType.User && account.AccountNumber == accountNumber)
            .Select(account => new AccountLookupResponse(
                account.AccountNumber,
                account.User!.Username))
            .FirstOrDefaultAsync(cancellationToken);

        return account ?? throw new AccountNotFoundException();
    }
}
