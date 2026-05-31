using HeroSavings.Application.MovementTypes;
using HeroSavings.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace HeroSavings.Presentation.Controllers;

[ApiController]
[Route("api/v1/movement-types")]
public sealed class MovementTypesController : ControllerBase
{
    private readonly IMovementTypeService _movementTypeService;

    public MovementTypesController(IMovementTypeService movementTypeService)
    {
        _movementTypeService = movementTypeService;
    }

    [HttpPost]
    public async Task<ActionResult<MovementTypeResponse>> Create(
        CreateMovementTypeRequest request,
        CancellationToken cancellationToken)
    {
        MovementTypeResponse response = await _movementTypeService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(List), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MovementTypeResponse>> Update(
        Guid id,
        UpdateMovementTypeRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _movementTypeService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _movementTypeService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<MovementTypeResponse>>> List(
        [FromQuery] MovementDirection? direction,
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken)
    {
        return Ok(await _movementTypeService.ListAsync(new MovementTypeQuery(direction, includeInactive), cancellationToken));
    }
}
