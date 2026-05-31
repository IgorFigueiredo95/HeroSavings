namespace HeroSavings.Application.MovementTypes;

public interface IMovementTypeService
{
    Task<MovementTypeResponse> CreateAsync(CreateMovementTypeRequest request, CancellationToken cancellationToken);

    Task<MovementTypeResponse> UpdateAsync(Guid id, UpdateMovementTypeRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MovementTypeResponse>> ListAsync(MovementTypeQuery query, CancellationToken cancellationToken);
}
