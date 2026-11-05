namespace Wallet.Exceptions;

public sealed class InvalidResetTokenException()
    : Exception("Invalid or expired reset token.");
