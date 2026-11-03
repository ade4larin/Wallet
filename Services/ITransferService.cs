using Wallet.Dtos;

namespace Wallet.Services;

public interface ITransferService
{
    Task<TransferResponse> TransferAsync(
        int senderUserId,
        TransferRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken);
}
