namespace Wallet.Exceptions;

public sealed class InvalidPinException(int attemptsRemaining)
    : Exception($"Invalid PIN. {attemptsRemaining} attempt(s) remaining.");
