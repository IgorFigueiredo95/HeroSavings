using HeroSavings.Domain.Enums;

namespace HeroSavings.Domain.Entities;

public sealed class MovementType
{
    private MovementType()
    {
        Name = string.Empty;
    }

    private MovementType(Guid id, string name, MovementDirection direction, DateTimeOffset createdAt)
    {
        Id = id;
        Name = NormalizeName(name);
        Direction = direction;
        IsActive = true;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public MovementDirection Direction { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static MovementType Create(string name, MovementDirection direction, DateTimeOffset createdAt)
    {
        return new MovementType(Guid.NewGuid(), name, direction, createdAt);
    }

    public void Update(string name, MovementDirection direction)
    {
        Name = NormalizeName(name);
        Direction = direction;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static string NormalizeName(string name)
    {
        return name.Trim();
    }
}
