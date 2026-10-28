using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Wallet.Data;
using Wallet.Dtos;
using Wallet.Entities;
using Wallet.Exceptions;

namespace Wallet.Services;

public sealed class AuthService(WalletDbContext db, ITokenService tokenService) : IAuthService
{
    private const int AccountNumberLength = 10;

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(user => user.Email == request.Email, cancellationToken))
        {
            throw new DuplicateEmailException();
        }

        if (await db.Users.AnyAsync(user => user.Username == request.Username, cancellationToken))
        {
            throw new DuplicateUsernameException();
        }

        var accountNumber = await GenerateAvailableAccountNumberAsync(cancellationToken);
        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            PinHash = BCrypt.Net.BCrypt.HashPassword(request.Pin)
        };
        var account = new Account
        {
            User = user,
            AccountNumber = accountNumber,
            Type = AccountType.User,
            Balance = 0
        };

        db.Users.Add(user);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);

        return new RegisterResponse(user.Username, user.Email, account.AccountNumber);
    }

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await db.Users
            .SingleOrDefaultAsync(candidate => candidate.Email == request.Email, cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new InvalidCredentialsException();
        }

        return tokenService.CreateAccessToken(user.Id);
    }

    private async Task<string> GenerateAvailableAccountNumberAsync(CancellationToken cancellationToken)
    {
        string accountNumber;
        do
        {
            var digits = new char[AccountNumberLength];
            for (var index = 0; index < digits.Length; index++)
            {
                digits[index] = (char)('0' + RandomNumberGenerator.GetInt32(10));
            }

            accountNumber = new string(digits);
        }
        while (await db.Accounts.AnyAsync(
                   account => account.AccountNumber == accountNumber,
                   cancellationToken));

        return accountNumber;
    }
}
