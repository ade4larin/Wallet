using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Dtos;
using Wallet.Services;

namespace Wallet.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    private const string ForgotPasswordResponseMessage =
        "If an account exists for that email, password reset instructions will be provided.";

    /// <summary>Register a new wallet user.</summary>
    /// <remarks>Creates a user and a 10-digit wallet account. The username, email, password, and 4-digit PIN are validated before the account is created.</remarks>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var response = await authService.RegisterAsync(request, cancellationToken);
        return Ok(response);
    }

    /// <summary>Log in with email and password.</summary>
    /// <remarks>On success, sets an HttpOnly access_token cookie containing a JWT that expires after 60 minutes.</remarks>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        Response.Cookies.Append(
            AuthCookieDefaults.AccessTokenCookieName,
            result.AccessToken,
            CreateCookieOptions(result.ExpiresAtUtc));
        return Ok(new LoginResponse(result.ExpiresAtUtc));
    }

    /// <summary>Log out the current wallet session.</summary>
    /// <remarks>Clears the HttpOnly access_token cookie.</remarks>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(AuthCookieDefaults.AccessTokenCookieName, CreateCookieOptions());
        return NoContent();
    }

    /// <summary>Request a password reset token.</summary>
    /// <remarks>Returns the same response for registered and unregistered emails. In Development, the reset token is logged on the server.</remarks>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ForgotPasswordAsync(request.Email, cancellationToken);
        return Ok(new { message = ForgotPasswordResponseMessage });
    }

    /// <summary>Reset a password using a one-time token.</summary>
    /// <remarks>The token expires after 10 minutes and is invalidated after successful use.</remarks>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(request.Token, request.NewPassword, cancellationToken);
        return Ok();
    }

    private static CookieOptions CreateCookieOptions(DateTimeOffset? expires = null)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = expires
        };
    }
}
