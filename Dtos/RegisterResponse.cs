namespace Wallet.Dtos;

/// <summary>Public account details returned after registration.</summary>
public sealed record RegisterResponse(string Username, string Email, string AccountNumber);
