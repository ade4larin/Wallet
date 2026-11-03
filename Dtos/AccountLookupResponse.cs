namespace Wallet.Dtos;

/// <summary>Public account identifier and owner's username.</summary>
public sealed record AccountLookupResponse(string AccountNumber, string AccountName);
