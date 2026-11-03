namespace Wallet.Dtos;

/// <summary>Details of a completed transfer.</summary>
public sealed record TransferResponse(
    string Reference,
    long Amount,
    string RecipientName,
    string RecipientAccountNumber,
    long NewBalance,
    DateTimeOffset CreatedAt);
