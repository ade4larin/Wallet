    using Microsoft.EntityFrameworkCore;
    using Wallet.Data;
    using Wallet.Exceptions;

    namespace Wallet.Services;

    public sealed class PinService(WalletDbContext db) : IPinService
    {
        public async Task VerifyPinAsync(
            int userId,
            string pin,
            CancellationToken cancellationToken)
        {
            await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var user = await db.Users
                .FromSqlInterpolated($"SELECT * FROM users WHERE id = {userId} FOR UPDATE")
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new AccountNotFoundException();

            var now = DateTime.UtcNow;
            if (user.PinLockedUntil is DateTime lockedUntil && lockedUntil > now)
            {
                var remainingMinutes = Math.Max(1, (int)Math.Ceiling((lockedUntil - now).TotalMinutes));
                throw new PinLockedException(remainingMinutes);
            }

            if (!BCrypt.Net.BCrypt.Verify(pin, user.PinHash))
            {
                user.FailedPinAttempts++;
                if (user.FailedPinAttempts >= WalletLimits.MaxPinAttempts)
                {
                    user.PinLockedUntil = now.AddMinutes(WalletLimits.PinLockoutMinutes);
                }

                var attemptsRemaining = Math.Max(0, WalletLimits.MaxPinAttempts - user.FailedPinAttempts);
                await db.SaveChangesAsync(cancellationToken);
                await dbTransaction.CommitAsync(cancellationToken);

                // Commit the failed attempt separately so a rejected transfer cannot roll it back.
                throw new InvalidPinException(attemptsRemaining);
            }

            user.FailedPinAttempts = 0;
            user.PinLockedUntil = null;
            await db.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
        }
    }
