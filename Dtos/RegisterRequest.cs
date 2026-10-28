using System.ComponentModel.DataAnnotations;

namespace Wallet.Dtos;

/// <summary>Credentials and account details for a new wallet user.</summary>
public sealed record RegisterRequest
{
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public required string Username { get; init; }

    [Required]
    [EmailAddress]
    public required string Email { get; init; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long.")]
    public required string Password { get; init; }

    [Required]
    [RegularExpression(@"^[0-9]{4}$", ErrorMessage = "PIN must be exactly 4 digits.")]
    public required string Pin { get; init; }
}
