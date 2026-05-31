using HeroSavings.Domain.Enums;

namespace HeroSavings.Application.Transactions;

public sealed record CreateTransactionRequest(
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredAt,
    string Description,
    Guid MovementTypeId);

public sealed record UpdateTransactionRequest(
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredAt,
    string Description,
    Guid MovementTypeId);

public sealed record TransactionResponse(
    Guid Id,
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredAt,
    string Description,
    Guid MovementTypeId,
    string MovementTypeName,
    MovementDirection Direction,
    DateTimeOffset CreatedAt);

public sealed record TransactionQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    decimal? ExactAmount,
    decimal? MinAmount,
    decimal? MaxAmount,
    string? Description,
    Guid? MovementTypeId,
    MovementDirection? Direction,
    string? Currency,
    string? SortBy,
    string? SortDirection,
    int Page = 1,
    int PageSize = 50);

public sealed record BalanceQuery(
    DateTimeOffset From,
    DateTimeOffset To,
    BalanceGroupPeriod GroupBy,
    string? Currency);

public enum BalanceGroupPeriod
{
    Day = 1,
    Week = 2,
    Month = 3,
    Year = 4
}

public sealed record BalanceResponse(IReadOnlyCollection<CurrencyBalanceResponse> Items);

public sealed record CurrencyBalanceResponse(
    string Currency,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal NetBalance,
    IReadOnlyCollection<BalanceBucketResponse> Buckets);

public sealed record BalanceBucketResponse(
    DateTimeOffset PeriodStart,
    DateTimeOffset PeriodEnd,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal NetBalance);
