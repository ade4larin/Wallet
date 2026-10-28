namespace Wallet.Entities;

public class LedgerEntry
{
    public int Id { get; set; }
    public int TransactionId { get; set; }
    public int AccountId { get; set; }
    public Direction Direction { get; set; }
    public long Amount { get; set; }
    public long BalanceAfter { get; set; }
    public DateTime CreatedAt { get; set; }

    public Transaction Transaction { get; set; } = null!;
    public Account Account { get; set; } = null!;
}
