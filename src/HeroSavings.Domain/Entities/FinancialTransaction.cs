namespace HeroSavings.Domain.Entities;

public sealed class FinancialTransaction
{
    private FinancialTransaction()
    {
        Currency = string.Empty;
        Description = string.Empty;
    }

    private FinancialTransaction(
        Guid id,
        decimal amount,
        string currency,
        DateTimeOffset occurredAt,
        string description,
        Guid movementTypeId,
        DateTimeOffset createdAt)
    {
        Id = id;
        Amount = amount;
        Currency = NormalizeCurrency(currency);
        OccurredAt = occurredAt;
        Description = description.Trim();
        MovementTypeId = movementTypeId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    public string Description { get; private set; }
    public Guid MovementTypeId { get; private set; }
    public MovementType? MovementType { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static FinancialTransaction Create(
        decimal amount,
        string currency,
        DateTimeOffset occurredAt,
        string description,
        Guid movementTypeId,
        DateTimeOffset createdAt)
    {
        return new FinancialTransaction(Guid.NewGuid(), amount, currency, occurredAt, description, movementTypeId, createdAt);
    }

    public void Update(decimal amount, string currency, DateTimeOffset occurredAt, string description, Guid movementTypeId)
    {
        Amount = amount;
        Currency = NormalizeCurrency(currency);
        OccurredAt = occurredAt;
        Description = description.Trim();
        MovementTypeId = movementTypeId;
    }

    private static string NormalizeCurrency(string currency)
    {
        return currency.Trim().ToUpperInvariant();
    }
}
