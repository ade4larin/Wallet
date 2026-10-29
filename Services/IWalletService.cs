using Wallet.Dtos;

namespace Wallet.Services;

public interface IWalletService
{
    Task<FundResponse> FundAsync(
        int userId,
        long amount,
        string idempotencyKey,
        CancellationToken cancellationToken);
}
