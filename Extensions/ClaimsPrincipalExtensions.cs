using System.Globalization;
using System.Security.Claims;

namespace Wallet.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirst("sub")?.Value;
        if (!int.TryParse(subject, NumberStyles.None, CultureInfo.InvariantCulture, out var userId)
            || userId <= 0)
        {
            throw new UnauthorizedAccessException("The authenticated user ID claim is missing or invalid.");
        }

        return userId;
    }
}
