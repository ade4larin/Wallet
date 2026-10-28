namespace Wallet.Entities;

public class Transaction
{
    public int Id { get; set; }
    public string Reference { get; set; } = null!;
    public string IdempotencyKey { get; set; } = null!;
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; }
    public long Amount { get; set; }
    public string? Narration { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<LedgerEntry> LedgerEntries { get; set; } = [];
}
