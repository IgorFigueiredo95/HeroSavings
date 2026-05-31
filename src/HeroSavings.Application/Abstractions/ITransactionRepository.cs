using HeroSavings.Application.Common;
using HeroSavings.Application.Transactions;
using HeroSavings.Domain.Entities;

namespace HeroSavings.Application.Abstractions;

public interface ITransactionRepository
{
    Task AddAsync(FinancialTransaction transaction, CancellationToken cancellationToken);

    Task AddRangeAsync(IEnumerable<FinancialTransaction> transactions, CancellationToken cancellationToken);

    Task<FinancialTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<FinancialTransaction>> ListAsync(TransactionQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<FinancialTransaction>> ListForBalanceAsync(BalanceQuery query, CancellationToken cancellationToken);

    Task<bool> ExistsByMovementTypeIdAsync(Guid movementTypeId, CancellationToken cancellationToken);

    void Remove(FinancialTransaction transaction);
}
