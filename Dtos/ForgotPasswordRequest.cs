using System.ComponentModel.DataAnnotations;

namespace Wallet.Dtos;

/// <summary>Identifies the account requesting a password reset.</summary>
public sealed record ForgotPasswordRequest
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public required string Email { get; init; }
}
