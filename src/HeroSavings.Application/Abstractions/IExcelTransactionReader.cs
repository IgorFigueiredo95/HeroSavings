using HeroSavings.Application.Import;

namespace HeroSavings.Application.Abstractions;

public interface IExcelTransactionReader
{
    Task<IReadOnlyCollection<ImportTransactionRow>> ReadAsync(Stream file, CancellationToken cancellationToken);
}
