using HeroSavings.Domain.Enums;

namespace HeroSavings.Application.Import;

public sealed record ImportTransactionRow(
    int RowNumber,
    decimal? Amount,
    string? Currency,
    DateTimeOffset? OccurredAt,
    string? Description,
    MovementDirection? Direction,
    string? MovementTypeName);

public sealed record ImportTransactionsResult(
    int TotalRows,
    int ImportedRows,
    IReadOnlyCollection<ImportRowError> Errors);

public sealed record ImportRowError(int RowNumber, string Field, string Message);
