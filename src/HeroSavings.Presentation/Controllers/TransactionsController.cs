using HeroSavings.Application.Import;
using HeroSavings.Application.Transactions;
using HeroSavings.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HeroSavings.Presentation.Controllers;

[ApiController]
[Route("api/v1/transactions")]
public sealed class TransactionsController : ControllerBase
{
    private readonly ITransactionService _transactionService;

    public TransactionsController(ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpPost]
    public async Task<ActionResult<TransactionResponse>> Create(
        CreateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        TransactionResponse response = await _transactionService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(List), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TransactionResponse>> Update(
        Guid id,
        UpdateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _transactionService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _transactionService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult> List(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] decimal? exactAmount,
        [FromQuery] decimal? minAmount,
        [FromQuery] decimal? maxAmount,
        [FromQuery] string? description,
        [FromQuery] Guid? movementTypeId,
        [FromQuery] MovementDirection? direction,
        [FromQuery] string? currency,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortDirection,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        TransactionQuery query = new(
            from,
            to,
            exactAmount,
            minAmount,
            maxAmount,
            description,
            movementTypeId,
            direction,
            currency,
            sortBy,
            sortDirection,
            page,
            pageSize);

        return Ok(await _transactionService.ListAsync(query, cancellationToken));
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ImportTransactionsResult>> Import(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            return BadRequest(new { message = "Import file is required." });
        }

        await using Stream stream = file.OpenReadStream();
        ImportTransactionsResult result = await _transactionService.ImportAsync(stream, cancellationToken);

        if (result.Errors.Count > 0)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }
}
