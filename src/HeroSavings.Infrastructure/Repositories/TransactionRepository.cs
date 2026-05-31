using HeroSavings.Application.Abstractions;
using HeroSavings.Application.Common;
using HeroSavings.Application.Transactions;
using HeroSavings.Domain.Entities;
using HeroSavings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HeroSavings.Infrastructure.Repositories;

public sealed class TransactionRepository : ITransactionRepository
{
    private readonly HeroSavingsDbContext _dbContext;

    public TransactionRepository(HeroSavingsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(FinancialTransaction transaction, CancellationToken cancellationToken)
    {
        await _dbContext.Transactions.AddAsync(transaction, cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<FinancialTransaction> transactions, CancellationToken cancellationToken)
    {
        await _dbContext.Transactions.AddRangeAsync(transactions, cancellationToken);
    }

    public Task<FinancialTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.Transactions
            .Include(transaction => transaction.MovementType)
            .FirstOrDefaultAsync(transaction => transaction.Id == id, cancellationToken);
    }

    public async Task<PagedResult<FinancialTransaction>> ListAsync(TransactionQuery query, CancellationToken cancellationToken)
    {
        IQueryable<FinancialTransaction> transactions = ApplyFilters(BaseQuery(), query);

        int totalItems = await transactions.CountAsync(cancellationToken);

        FinancialTransaction[] items = await ApplySorting(transactions, query)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToArrayAsync(cancellationToken);

        return new PagedResult<FinancialTransaction>(items, query.Page, query.PageSize, totalItems);
    }

    public async Task<IReadOnlyCollection<FinancialTransaction>> ListForBalanceAsync(BalanceQuery query, CancellationToken cancellationToken)
    {
        IQueryable<FinancialTransaction> transactions = BaseQuery()
            .Where(transaction => transaction.OccurredAt >= query.From && transaction.OccurredAt <= query.To);

        if (!string.IsNullOrWhiteSpace(query.Currency))
        {
            transactions = transactions.Where(transaction => transaction.Currency == query.Currency);
        }

        return await transactions.ToArrayAsync(cancellationToken);
    }

    public Task<bool> ExistsByMovementTypeIdAsync(Guid movementTypeId, CancellationToken cancellationToken)
    {
        return _dbContext.Transactions.AnyAsync(transaction => transaction.MovementTypeId == movementTypeId, cancellationToken);
    }

    public void Remove(FinancialTransaction transaction)
    {
        _dbContext.Transactions.Remove(transaction);
    }

    private IQueryable<FinancialTransaction> BaseQuery()
    {
        return _dbContext.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.MovementType);
    }

    private static IQueryable<FinancialTransaction> ApplyFilters(IQueryable<FinancialTransaction> transactions, TransactionQuery query)
    {
        if (query.From.HasValue)
        {
            transactions = transactions.Where(transaction => transaction.OccurredAt >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            transactions = transactions.Where(transaction => transaction.OccurredAt <= query.To.Value);
        }

        if (query.ExactAmount.HasValue)
        {
            transactions = transactions.Where(transaction => transaction.Amount == query.ExactAmount.Value);
        }

        if (query.MinAmount.HasValue)
        {
            transactions = transactions.Where(transaction => transaction.Amount >= query.MinAmount.Value);
        }

        if (query.MaxAmount.HasValue)
        {
            transactions = transactions.Where(transaction => transaction.Amount <= query.MaxAmount.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Description))
        {
            string description = query.Description.Trim().ToUpperInvariant();
            transactions = transactions.Where(transaction => transaction.Description.ToUpper().Contains(description));
        }

        if (query.MovementTypeId.HasValue)
        {
            transactions = transactions.Where(transaction => transaction.MovementTypeId == query.MovementTypeId.Value);
        }

        if (query.Direction.HasValue)
        {
            transactions = transactions.Where(transaction => transaction.MovementType!.Direction == query.Direction.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Currency))
        {
            transactions = transactions.Where(transaction => transaction.Currency == query.Currency);
        }

        return transactions;
    }

    private static IQueryable<FinancialTransaction> ApplySorting(IQueryable<FinancialTransaction> transactions, TransactionQuery query)
    {
        bool descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        string sortBy = query.SortBy?.Trim().ToLowerInvariant() ?? "occurredat";

        return sortBy switch
        {
            "amount" => descending
                ? transactions.OrderByDescending(transaction => transaction.Amount)
                : transactions.OrderBy(transaction => transaction.Amount),
            "description" => descending
                ? transactions.OrderByDescending(transaction => transaction.Description)
                : transactions.OrderBy(transaction => transaction.Description),
            "createdat" => descending
                ? transactions.OrderByDescending(transaction => transaction.CreatedAt)
                : transactions.OrderBy(transaction => transaction.CreatedAt),
            _ => descending
                ? transactions.OrderByDescending(transaction => transaction.OccurredAt)
                : transactions.OrderBy(transaction => transaction.OccurredAt)
        };
    }
}
