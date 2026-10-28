namespace Wallet.Entities;

public class Account
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public required string AccountNumber { get; set; }
    public long Balance { get; set; }
    public AccountType Type { get; set; }
    public DateTime CreatedAt { get; set; }

    public User? User { get; set; }
    public ICollection<LedgerEntry> LedgerEntries { get; set; } = [];
}
