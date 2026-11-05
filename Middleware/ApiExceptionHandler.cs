using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Wallet.Exceptions;

namespace Wallet.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            DuplicateEmailException => (StatusCodes.Status409Conflict, "Email already registered"),
            DuplicateUsernameException => (StatusCodes.Status409Conflict, "Username already registered"),
            InvalidCredentialsException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            InvalidResetTokenException => (StatusCodes.Status400BadRequest, "Invalid reset token"),
            InsufficientSystemFundsException => (StatusCodes.Status503ServiceUnavailable, "Funding unavailable"),
            IdempotencyKeyConflictException => (StatusCodes.Status409Conflict, "Idempotency key conflict"),
            AccountNotFoundException => (StatusCodes.Status404NotFound, "Account not found"),
            InvalidPinException => (StatusCodes.Status403Forbidden, "Invalid PIN"),
            PinLockedException => (StatusCodes.Status423Locked, "PIN locked"),
            InsufficientFundsException => (StatusCodes.Status422UnprocessableEntity, "Insufficient funds"),
            SelfTransferException => (StatusCodes.Status400BadRequest, "Self-transfer is not allowed"),
            _ => (0, string.Empty)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled API exception: {Title}", title);

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception.Message,
            Instance = httpContext.Request.Path
        }, cancellationToken);

        return true;
    }
}
