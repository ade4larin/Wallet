using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Dtos;
using Wallet.Extensions;
using Wallet.Services;

namespace Wallet.Controllers;

[ApiController]
[Authorize]
[Route("wallet")]
public sealed class WalletController(IWalletService walletService) : ControllerBase
{
    [HttpPost("fund")]
    [ProducesResponseType(typeof(FundResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<FundResponse>> Fund(
        FundRequest request,
        CancellationToken cancellationToken)
    {
        if (!Request.TryGetIdempotencyKey(out var idempotencyKey, out var problemDetails))
        {
            return BadRequest(problemDetails);
        }

        var response = await walletService.FundAsync(
            User.GetUserId(),
            request.Amount,
            idempotencyKey,
            cancellationToken);
        return Ok(response);
    }
}
