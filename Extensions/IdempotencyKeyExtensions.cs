using Microsoft.AspNetCore.Mvc;
using Wallet.Services;

namespace Wallet.Extensions;

public static class IdempotencyKeyExtensions
{
    private const string HeaderName = "Idempotency-Key";

    public static bool TryGetIdempotencyKey(
        this HttpRequest request,
        out string idempotencyKey,
        out ProblemDetails? problemDetails)
    {
        idempotencyKey = request.Headers[HeaderName].ToString();
        if (string.IsNullOrWhiteSpace(idempotencyKey)
            || idempotencyKey.Length > WalletLimits.IdempotencyKeyMaxLength)
        {
            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid Idempotency-Key header",
                Detail = $"The Idempotency-Key header is required and must be at most {WalletLimits.IdempotencyKeyMaxLength} characters."
            };
            return false;
        }

        problemDetails = null;
        return true;
    }
}
