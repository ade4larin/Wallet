namespace Wallet.Services;

public interface IPinService
{
    Task VerifyPinAsync(int userId, string pin, CancellationToken cancellationToken);
}
