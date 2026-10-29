namespace Wallet.Services;

public static class WalletLimits
{
    public const long MinTransferKobo = 5_000;
    public const long MaxTransferKobo = 100_000_000;
    public const long MinFundingKobo = 5_000;
    public const long MaxFundingKobo = 100_000_000;
}
