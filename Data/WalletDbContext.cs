using Microsoft.EntityFrameworkCore;
using Wallet.Entities;

namespace Wallet.Data;

public class WalletDbContext(DbContextOptions<WalletDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.Username).HasColumnName("username").IsRequired();
            entity.Property(user => user.Email).HasColumnName("email").IsRequired();
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(user => user.PinHash).HasColumnName("pin_hash").IsRequired();
            entity.Property(user => user.FailedPinAttempts)
                .HasColumnName("failed_pin_attempts")
                .HasDefaultValue(0);
            entity.Property(user => user.PinLockedUntil).HasColumnName("pin_locked_until");
            entity.Property(user => user.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

            entity.HasIndex(user => user.Username).IsUnique();
            entity.HasIndex(user => user.Email).IsUnique();
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("accounts", table =>
                table.HasCheckConstraint(
                    "CK_accounts_balance_nonnegative",
                    "balance >= 0"));
            entity.HasKey(account => account.Id);
            entity.Property(account => account.Id).HasColumnName("id");
            entity.Property(account => account.UserId).HasColumnName("user_id");
            entity.Property(account => account.AccountNumber).HasColumnName("account_number").IsRequired();
            entity.Property(account => account.Balance).HasColumnName("balance");
            entity.Property(account => account.Type)
                .HasColumnName("type")
                .HasConversion<string>()
                .IsRequired();
            entity.Property(account => account.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

            entity.HasIndex(account => account.AccountNumber).IsUnique();
            entity.HasOne(account => account.User)
                .WithMany(user => user.Accounts)
                .HasForeignKey(account => account.UserId);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("transactions");
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.Id).HasColumnName("id");
            entity.Property(transaction => transaction.Reference).HasColumnName("reference").IsRequired();
            entity.Property(transaction => transaction.IdempotencyKey).HasColumnName("idempotency_key").IsRequired();
            entity.Property(transaction => transaction.Type)
                .HasColumnName("type")
                .HasConversion<string>()
                .IsRequired();
            entity.Property(transaction => transaction.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .IsRequired();
            entity.Property(transaction => transaction.Amount).HasColumnName("amount");
            entity.Property(transaction => transaction.Narration).HasColumnName("narration");
            entity.Property(transaction => transaction.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

            entity.HasIndex(transaction => transaction.Reference).IsUnique();
            entity.HasIndex(transaction => transaction.IdempotencyKey).IsUnique();
        });

        modelBuilder.Entity<LedgerEntry>(entity =>
        {
            entity.ToTable("ledger_entries");
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Id).HasColumnName("id");
            entity.Property(entry => entry.TransactionId).HasColumnName("transaction_id");
            entity.Property(entry => entry.AccountId).HasColumnName("account_id");
            entity.Property(entry => entry.Direction)
                .HasColumnName("direction")
                .HasConversion<string>()
                .IsRequired();
            entity.Property(entry => entry.Amount).HasColumnName("amount");
            entity.Property(entry => entry.BalanceAfter).HasColumnName("balance_after");
            entity.Property(entry => entry.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

            entity.HasIndex(entry => entry.AccountId);
            entity.HasIndex(entry => entry.TransactionId);
            entity.HasOne(entry => entry.Account)
                .WithMany(account => account.LedgerEntries)
                .HasForeignKey(entry => entry.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(entry => entry.Transaction)
                .WithMany(transaction => transaction.LedgerEntries)
                .HasForeignKey(entry => entry.TransactionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.ToTable("password_reset_tokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.Id).HasColumnName("id");
            entity.Property(token => token.UserId).HasColumnName("user_id");
            entity.Property(token => token.TokenHash).HasColumnName("token_hash").IsRequired();
            entity.Property(token => token.ExpiresAt).HasColumnName("expires_at");
            entity.Property(token => token.UsedAt).HasColumnName("used_at");
            entity.Property(token => token.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasOne(token => token.User)
                .WithMany(user => user.PasswordResetTokens)
                .HasForeignKey(token => token.UserId);
        });
    }
}
