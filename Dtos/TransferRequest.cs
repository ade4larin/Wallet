using System.ComponentModel.DataAnnotations;
using Wallet.Services;

namespace Wallet.Dtos;

/// <summary>Recipient, amount, PIN, and optional narration for a wallet transfer.</summary>
public sealed record TransferRequest
{
    [Required]
    [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Account number must be exactly 10 digits.")]
    public required string AccountNumber { get; init; }

    [Range(
        WalletLimits.MinTransferKobo,
        WalletLimits.MaxTransferKobo,
        ErrorMessage = "Transfer amount must be between 5,000 and 100,000,000 kobo.")]
    public long Amount { get; init; }

    [Required]
    [RegularExpression(@"^[0-9]{4}$", ErrorMessage = "PIN must be exactly 4 digits.")]
    public required string Pin { get; init; }

    [StringLength(
        WalletLimits.MaxNarrationLength,
        ErrorMessage = "Narration cannot exceed 100 characters.")]
    public string? Narration { get; init; }
}
