namespace Wallet.Dtos;

/// <summary>Account details for the authenticated user.</summary>
public sealed record AccountResponse(string Username, string AccountNumber, long Balance);
