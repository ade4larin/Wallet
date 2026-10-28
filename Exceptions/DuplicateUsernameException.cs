namespace Wallet.Exceptions;

public sealed class DuplicateUsernameException() : Exception("An account with this username already exists.");
