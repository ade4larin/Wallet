using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wallet.Data;
using Wallet.Dtos;
using Wallet.Entities;
using Wallet.Exceptions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Wallet.Services;

public sealed class AuthService(
    WalletDbContext db,
    ITokenService tokenService,
    IWebHostEnvironment environment,
    ILogger<AuthService> logger) : IAuthService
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

    public async Task<LoginResult> LoginAsync(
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

    public async Task ForgotPasswordAsync(string email, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .SingleOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);
        if (user is null)
        {
            return;
        }

        var token = Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(WalletLimits.PasswordResetTokenBytes))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var now = DateTime.UtcNow;
        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            TokenHash = HashResetToken(token),
            ExpiresAt = now.AddMinutes(WalletLimits.PasswordResetTokenMinutes),
            CreatedAt = now
        });
        await db.SaveChangesAsync(cancellationToken);

        if (environment.IsDevelopment())
        {
            logger.LogInformation(
                "Development password reset token for user {UserId}: {ResetToken}",
                user.Id,
                token);
        }
    }

    public async Task ResetPasswordAsync(
        string token,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var tokenHash = HashResetToken(token);
        var now = DateTime.UtcNow;
        await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var resetToken = await db.PasswordResetTokens
            .FromSqlInterpolated(
                $"SELECT * FROM password_reset_tokens WHERE token_hash = {tokenHash} AND used_at IS NULL AND expires_at > {now} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidResetTokenException();

        var user = await db.Users
            .SingleOrDefaultAsync(candidate => candidate.Id == resetToken.UserId, cancellationToken)
            ?? throw new InvalidResetTokenException();

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        resetToken.UsedAt = now;
        await db.PasswordResetTokens
            .Where(otherToken =>
                otherToken.UserId == user.Id
                && otherToken.Id != resetToken.Id
                && otherToken.UsedAt == null)
            .ExecuteUpdateAsync(
                updates => updates.SetProperty(otherToken => otherToken.UsedAt, now),
                cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await dbTransaction.CommitAsync(cancellationToken);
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

    private static string HashResetToken(string token)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        return Convert.ToHexString(SHA256.HashData(tokenBytes));
    }
}
