using System.ComponentModel.DataAnnotations;

namespace Wallet.Dtos;

/// <summary>One-time reset token and the new account password.</summary>
public sealed record ResetPasswordRequest
{
    [Required(ErrorMessage = "Reset token is required.")]
    public required string Token { get; init; }

    [Required(ErrorMessage = "New password is required.")]
    [MinLength(8, ErrorMessage = "New password must be at least 8 characters long.")]
    public required string NewPassword { get; init; }
}
