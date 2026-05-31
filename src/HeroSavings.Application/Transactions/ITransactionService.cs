using HeroSavings.Application.Common;
using HeroSavings.Application.Import;

namespace HeroSavings.Application.Transactions;

public interface ITransactionService
{
    Task<TransactionResponse> CreateAsync(CreateTransactionRequest request, CancellationToken cancellationToken);

    Task<TransactionResponse> UpdateAsync(Guid id, UpdateTransactionRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<TransactionResponse>> ListAsync(TransactionQuery query, CancellationToken cancellationToken);

    Task<BalanceResponse> GetBalanceAsync(BalanceQuery query, CancellationToken cancellationToken);

    Task<ImportTransactionsResult> ImportAsync(Stream file, CancellationToken cancellationToken);
}
