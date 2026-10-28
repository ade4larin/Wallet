namespace Wallet.Dtos;

/// <summary>JWT access token and its UTC expiration time.</summary>
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAtUtc);
