namespace Wallet.Exceptions;

public sealed class IdempotencyKeyConflictException()
    : Exception("The idempotency key has already been used for a different request.");
