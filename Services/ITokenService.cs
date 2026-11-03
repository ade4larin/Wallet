namespace Wallet.Services;

public interface ITokenService
{
    LoginResult CreateAccessToken(int userId);
}
