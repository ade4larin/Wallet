namespace Wallet.Dtos;

/// <summary>UTC expiration time of the authenticated session.</summary>
public sealed record LoginResponse(DateTimeOffset ExpiresAtUtc);
