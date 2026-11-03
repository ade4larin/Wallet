using Wallet.Dtos;

namespace Wallet.Services;

public interface IHistoryService
{
    Task<PagedResponse<TransactionHistoryItem>> GetHistoryAsync(
        int userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
