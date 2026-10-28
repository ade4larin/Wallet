using System.ComponentModel.DataAnnotations;

namespace Wallet.Dtos;

/// <summary>Credentials used to log in to a wallet account.</summary>
public sealed record LoginRequest
{
    [Required]
    [EmailAddress]
    public required string Email { get; init; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
    public required string Password { get; init; }
}
