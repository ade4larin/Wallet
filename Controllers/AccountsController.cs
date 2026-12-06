using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Dtos;
using Wallet.Extensions;
using Wallet.Services;

namespace Wallet.Controllers;

[ApiController]
[Authorize]
[Route("accounts")]
public sealed class AccountsController(IAccountService accountService) : ControllerBase
{
    /// <summary>Get the authenticated user's account.</summary>
    /// <remarks>Returns the account number, display name, and current balance in kobo.</remarks>
    [HttpGet("me")]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountResponse>> GetMyAccount(CancellationToken cancellationToken)
    {
        var response = await accountService.GetMyAccountAsync(User.GetUserId(), cancellationToken);
        return Ok(response);
    }

    /// <summary>Look up a wallet account by its 10-digit number.</summary>
    /// <remarks>Returns only public account details: account number and username.</remarks>
    [HttpGet("lookup/{accountNumber}")]
    [ProducesResponseType(typeof(AccountLookupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountLookupResponse>> Lookup(
        [FromRoute, RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Account number must be exactly 10 digits.")]
        string accountNumber,
        CancellationToken cancellationToken)
    {
        var response = await accountService.LookupAsync(accountNumber, cancellationToken);
        return Ok(response);
    }
}
