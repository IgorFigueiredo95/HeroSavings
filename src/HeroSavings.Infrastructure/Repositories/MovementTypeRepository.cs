using HeroSavings.Application.Abstractions;
using HeroSavings.Application.MovementTypes;
using HeroSavings.Domain.Entities;
using HeroSavings.Domain.Enums;
using HeroSavings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HeroSavings.Infrastructure.Repositories;

public sealed class MovementTypeRepository : IMovementTypeRepository
{
    private readonly HeroSavingsDbContext _dbContext;

    public MovementTypeRepository(HeroSavingsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(MovementType movementType, CancellationToken cancellationToken)
    {
        await _dbContext.MovementTypes.AddAsync(movementType, cancellationToken);
    }

    public Task<MovementType?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.MovementTypes.FirstOrDefaultAsync(movementType => movementType.Id == id, cancellationToken);
    }

    public Task<MovementType?> FindByNameAndDirectionAsync(string name, MovementDirection direction, CancellationToken cancellationToken)
    {
        string normalizedName = NormalizeName(name);

        return _dbContext.MovementTypes.FirstOrDefaultAsync(
            movementType => movementType.Name.ToUpper() == normalizedName && movementType.Direction == direction,
            cancellationToken);
    }

    public Task<bool> ExistsByNameAndDirectionAsync(string name, MovementDirection direction, Guid? exceptId, CancellationToken cancellationToken)
    {
        string normalizedName = NormalizeName(name);

        return _dbContext.MovementTypes.AnyAsync(
            movementType =>
                movementType.Name.ToUpper() == normalizedName &&
                movementType.Direction == direction &&
                (!exceptId.HasValue || movementType.Id != exceptId.Value),
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<MovementType>> ListAsync(MovementTypeQuery query, CancellationToken cancellationToken)
    {
        IQueryable<MovementType> movementTypes = _dbContext.MovementTypes.AsNoTracking();

        if (query.Direction.HasValue)
        {
            movementTypes = movementTypes.Where(movementType => movementType.Direction == query.Direction.Value);
        }

        if (!query.IncludeInactive)
        {
            movementTypes = movementTypes.Where(movementType => movementType.IsActive);
        }

        return await movementTypes
            .OrderBy(movementType => movementType.Direction)
            .ThenBy(movementType => movementType.Name)
            .ToArrayAsync(cancellationToken);
    }

    public void Remove(MovementType movementType)
    {
        _dbContext.MovementTypes.Remove(movementType);
    }

    private static string NormalizeName(string name)
    {
        return name.Trim().ToUpperInvariant();
    }
}
