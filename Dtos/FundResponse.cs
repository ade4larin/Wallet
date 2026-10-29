namespace Wallet.Dtos;

/// <summary>Details of a successful wallet funding transaction.</summary>
public sealed record FundResponse(
    string Reference,
    long Amount,
    long NewBalance,
    DateTimeOffset CreatedAt);
