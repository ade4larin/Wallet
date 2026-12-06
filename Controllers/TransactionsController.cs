using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Dtos;
using Wallet.Extensions;
using Wallet.Services;

namespace Wallet.Controllers;

[ApiController]
[Authorize]
[Route("transactions")]
public sealed class TransactionsController(IHistoryService historyService) : ControllerBase
{
    /// <summary>Get the authenticated user's transaction history.</summary>
    /// <remarks>Returns ledger entries owned by the caller, newest first, with database-side pagination.</remarks>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<TransactionHistoryItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponse<TransactionHistoryItem>>> GetHistory(
        [FromQuery] HistoryQuery query,
        CancellationToken cancellationToken)
    {
        var response = await historyService.GetHistoryAsync(
            User.GetUserId(),
            query.Page,
            query.PageSize,
            cancellationToken);
        return Ok(response);
    }
}
