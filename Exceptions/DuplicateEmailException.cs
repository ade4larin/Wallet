namespace Wallet.Exceptions;

public sealed class DuplicateEmailException() : Exception("An account with this email address already exists.");
