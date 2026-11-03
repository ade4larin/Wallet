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
