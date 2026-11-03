using Wallet.Entities;

namespace Wallet.Dtos;

/// <summary>One ledger entry from the authenticated user's transaction history.</summary>
public sealed record TransactionHistoryItem(
    string Reference,
    TransactionType Type,
    Direction Direction,
    long Amount,
    long BalanceAfter,
    string? Narration,
    TransactionStatus Status,
    string? CounterpartyName,
    string? CounterpartyAccountNumber,
    DateTimeOffset CreatedAt);
