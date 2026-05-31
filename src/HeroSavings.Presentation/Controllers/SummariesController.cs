using HeroSavings.Application.Transactions;
using Microsoft.AspNetCore.Mvc;

namespace HeroSavings.Presentation.Controllers;

[ApiController]
[Route("api/v1/summaries")]
public sealed class SummariesController : ControllerBase
{
    private readonly ITransactionService _transactionService;

    public SummariesController(ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpGet("balance")]
    public async Task<ActionResult<BalanceResponse>> GetBalance(
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        [FromQuery] BalanceGroupPeriod groupBy,
        [FromQuery] string? currency,
        CancellationToken cancellationToken)
    {
        BalanceQuery query = new(from, to, groupBy, currency);
        return Ok(await _transactionService.GetBalanceAsync(query, cancellationToken));
    }
}
