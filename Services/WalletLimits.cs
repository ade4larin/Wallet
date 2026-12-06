namespace Wallet.Services;

public static class WalletLimits
{
    // The system float starts at ₦1 trillion, stored as kobo.
    public const long SystemFloatStartingBalanceKobo = 100_000_000_000_000L;
    public const long MinTransferKobo = 5_000;
    public const long MaxTransferKobo = 100_000_000;
    public const long MinFundingKobo = 5_000;
    public const long MaxFundingKobo = 100_000_000;
    public const int MaxPinAttempts = 5;
    public const int PinLockoutMinutes = 30;
    public const int MaxNarrationLength = 100;
    public const int IdempotencyKeyMaxLength = 100;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;
    public const int PasswordResetTokenMinutes = 10;
    public const int PasswordResetTokenBytes = 32;
}
