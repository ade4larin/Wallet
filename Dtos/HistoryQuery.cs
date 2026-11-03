using System.ComponentModel.DataAnnotations;
using Wallet.Services;

namespace Wallet.Dtos;

/// <summary>Paging options for transaction history.</summary>
public sealed record HistoryQuery
{
    [Range(1, int.MaxValue, ErrorMessage = "Page must be at least 1.")]
    public int Page { get; init; } = 1;

    [Range(
        1,
        WalletLimits.MaxPageSize,
        ErrorMessage = "Page size must be between 1 and 50.")]
    public int PageSize { get; init; } = WalletLimits.DefaultPageSize;
}
