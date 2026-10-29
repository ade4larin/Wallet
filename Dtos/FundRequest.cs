using System.ComponentModel.DataAnnotations;
using Wallet.Services;

namespace Wallet.Dtos;

/// <summary>Amount to add to the authenticated user's wallet, in kobo.</summary>
public sealed record FundRequest
{
    [Range(
        WalletLimits.MinFundingKobo,
        WalletLimits.MaxFundingKobo,
        ErrorMessage = "Funding amount must be between 5,000 and 100,000,000 kobo.")]
    public long Amount { get; init; }
}
