namespace Wallet.Exceptions;

public sealed class PinLockedException(int remainingMinutes)
    : Exception($"PIN is locked. Try again in {remainingMinutes} minute(s).");
