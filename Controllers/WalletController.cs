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
    private const int IdempotencyKeyMaxLength = 100;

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
        var idempotencyKey = Request.Headers["Idempotency-Key"].ToString();
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > IdempotencyKeyMaxLength)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid Idempotency-Key header",
                Detail = $"The Idempotency-Key header is required and must be at most {IdempotencyKeyMaxLength} characters."
            });
        }

        var response = await walletService.FundAsync(
            User.GetUserId(),
            request.Amount,
            idempotencyKey,
            cancellationToken);
        return Ok(response);
    }
}
