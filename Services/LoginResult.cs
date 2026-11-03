namespace Wallet.Services;

public sealed record LoginResult(string AccessToken, DateTimeOffset ExpiresAtUtc);
