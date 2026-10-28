using Wallet.Dtos;

namespace Wallet.Services;

public interface ITokenService
{
    LoginResponse CreateAccessToken(int userId);
}
