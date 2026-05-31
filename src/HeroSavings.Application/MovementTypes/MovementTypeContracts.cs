using HeroSavings.Domain.Enums;

namespace HeroSavings.Application.MovementTypes;

public sealed record CreateMovementTypeRequest(string Name, MovementDirection Direction);

public sealed record UpdateMovementTypeRequest(string Name, MovementDirection Direction);

public sealed record MovementTypeResponse(
    Guid Id,
    string Name,
    MovementDirection Direction,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed record MovementTypeQuery(MovementDirection? Direction, bool IncludeInactive = false);
