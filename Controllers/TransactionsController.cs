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
