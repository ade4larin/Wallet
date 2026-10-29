namespace Wallet.Exceptions;

public sealed class InsufficientSystemFundsException()
    : Exception("Funding is temporarily unavailable.");
