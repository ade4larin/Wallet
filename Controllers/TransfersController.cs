using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Dtos;
using Wallet.Extensions;
using Wallet.Services;

namespace Wallet.Controllers;

[ApiController]
[Authorize]
[Route("transfers")]
public sealed class TransfersController(ITransferService transferService) : ControllerBase
{
    /// <summary>Transfer kobo to another wallet account.</summary>
    /// <remarks>Requires the sender's 4-digit PIN and a unique Idempotency-Key header. Transfers are limited to 5,000 through 100,000,000 kobo.</remarks>
    [HttpPost]
    [ProducesResponseType(typeof(TransferResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status423Locked)]
    public async Task<ActionResult<TransferResponse>> Transfer(
        TransferRequest request,
        CancellationToken cancellationToken)
    {
        if (!Request.TryGetIdempotencyKey(out var idempotencyKey, out var problemDetails))
        {
            return BadRequest(problemDetails);
        }

        var response = await transferService.TransferAsync(
            User.GetUserId(),
            request,
            idempotencyKey,
            cancellationToken);
        return Ok(response);
    }
}
