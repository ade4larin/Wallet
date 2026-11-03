using Wallet.Dtos;

namespace Wallet.Services;

public interface IAccountService
{
    Task<AccountResponse> GetMyAccountAsync(int userId, CancellationToken cancellationToken);
    Task<AccountLookupResponse> LookupAsync(string accountNumber, CancellationToken cancellationToken);
}
