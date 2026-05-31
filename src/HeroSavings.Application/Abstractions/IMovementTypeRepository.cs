using HeroSavings.Application.MovementTypes;
using HeroSavings.Domain.Entities;
using HeroSavings.Domain.Enums;

namespace HeroSavings.Application.Abstractions;

public interface IMovementTypeRepository
{
    Task AddAsync(MovementType movementType, CancellationToken cancellationToken);

    Task<MovementType?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<MovementType?> FindByNameAndDirectionAsync(string name, MovementDirection direction, CancellationToken cancellationToken);

    Task<bool> ExistsByNameAndDirectionAsync(string name, MovementDirection direction, Guid? exceptId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MovementType>> ListAsync(MovementTypeQuery query, CancellationToken cancellationToken);

    void Remove(MovementType movementType);
}
