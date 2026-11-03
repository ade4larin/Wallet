namespace Wallet.Exceptions;

public sealed class SelfTransferException()
    : Exception("A transfer cannot be sent to your own account.");
