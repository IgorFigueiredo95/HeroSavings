using FluentValidation;
using HeroSavings.Application.Abstractions;
using HeroSavings.Application.Common;
using HeroSavings.Application.Import;
using HeroSavings.Application.Validation;
using HeroSavings.Domain.Entities;
using HeroSavings.Domain.Enums;

namespace HeroSavings.Application.Transactions;

public sealed class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _transactions;
    private readonly IMovementTypeRepository _movementTypes;
    private readonly IExcelTransactionReader _excelReader;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateTransactionRequest> _createValidator;
    private readonly IValidator<UpdateTransactionRequest> _updateValidator;
    private readonly IValidator<TransactionQuery> _transactionQueryValidator;
    private readonly IValidator<BalanceQuery> _balanceQueryValidator;
    private readonly HashSet<string> _supportedCurrencies;

    public TransactionService(
        ITransactionRepository transactions,
        IMovementTypeRepository movementTypes,
        IExcelTransactionReader excelReader,
        IUnitOfWork unitOfWork,
        IValidator<CreateTransactionRequest> createValidator,
        IValidator<UpdateTransactionRequest> updateValidator,
        IValidator<TransactionQuery> transactionQueryValidator,
        IValidator<BalanceQuery> balanceQueryValidator,
        SupportedCurrencyOptions currencyOptions)
    {
        _transactions = transactions;
        _movementTypes = movementTypes;
        _excelReader = excelReader;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _transactionQueryValidator = transactionQueryValidator;
        _balanceQueryValidator = balanceQueryValidator;
        _supportedCurrencies = currencyOptions.ToNormalizedSet();
    }

    public async Task<TransactionResponse> CreateAsync(CreateTransactionRequest request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAppExceptionAsync(request, cancellationToken);
        string currency = NormalizeAndValidateCurrency(request.Currency);

        MovementType movementType = await GetActiveMovementTypeAsync(request.MovementTypeId, cancellationToken);
        FinancialTransaction transaction = FinancialTransaction.Create(
            request.Amount,
            currency,
            BusinessTime.Normalize(request.OccurredAt),
            request.Description,
            movementType.Id,
            BusinessTime.Now());

        await _transactions.AddAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(transaction, movementType);
    }

    public async Task<TransactionResponse> UpdateAsync(Guid id, UpdateTransactionRequest request, CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAppExceptionAsync(request, cancellationToken);
        string currency = NormalizeAndValidateCurrency(request.Currency);

        FinancialTransaction transaction = await _transactions.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Transaction was not found.");

        MovementType movementType = await GetActiveMovementTypeAsync(request.MovementTypeId, cancellationToken);
        transaction.Update(request.Amount, currency, BusinessTime.Normalize(request.OccurredAt), request.Description, movementType.Id);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(transaction, movementType);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        FinancialTransaction transaction = await _transactions.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Transaction was not found.");

        _transactions.Remove(transaction);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<TransactionResponse>> ListAsync(TransactionQuery query, CancellationToken cancellationToken)
    {
        await _transactionQueryValidator.ValidateAndThrowAppExceptionAsync(query, cancellationToken);

        string? currency = string.IsNullOrWhiteSpace(query.Currency)
            ? null
            : NormalizeAndValidateCurrency(query.Currency);

        TransactionQuery normalizedQuery = query with
        {
            From = query.From.HasValue ? BusinessTime.Normalize(query.From.Value) : null,
            To = query.To.HasValue ? BusinessTime.Normalize(query.To.Value) : null,
            Currency = currency
        };

        PagedResult<FinancialTransaction> result = await _transactions.ListAsync(normalizedQuery, cancellationToken);

        return new PagedResult<TransactionResponse>(
            result.Items.Select(transaction => Map(transaction, transaction.MovementType!)).ToArray(),
            result.Page,
            result.PageSize,
            result.TotalItems);
    }

    public async Task<BalanceResponse> GetBalanceAsync(BalanceQuery query, CancellationToken cancellationToken)
    {
        await _balanceQueryValidator.ValidateAndThrowAppExceptionAsync(query, cancellationToken);

        string? currency = string.IsNullOrWhiteSpace(query.Currency)
            ? null
            : NormalizeAndValidateCurrency(query.Currency);

        BalanceQuery normalizedQuery = query with
        {
            From = BusinessTime.Normalize(query.From),
            To = BusinessTime.Normalize(query.To),
            Currency = currency
        };

        IReadOnlyCollection<FinancialTransaction> transactions =
            await _transactions.ListForBalanceAsync(normalizedQuery, cancellationToken);

        CurrencyBalanceResponse[] items = transactions
            .GroupBy(transaction => transaction.Currency)
            .OrderBy(group => group.Key)
            .Select(group => BuildCurrencyBalance(group.Key, group, normalizedQuery.GroupBy))
            .ToArray();

        return new BalanceResponse(items);
    }

    public async Task<ImportTransactionsResult> ImportAsync(Stream file, CancellationToken cancellationToken)
    {
        IReadOnlyCollection<ImportTransactionRow> rows = await _excelReader.ReadAsync(file, cancellationToken);
        List<ImportRowError> errors = [];
        List<FinancialTransaction> transactions = [];

        foreach (ImportTransactionRow row in rows)
        {
            FinancialTransaction? transaction = await TryBuildImportedTransactionAsync(row, errors, cancellationToken);
            if (transaction is not null)
            {
                transactions.Add(transaction);
            }
        }

        if (errors.Count > 0)
        {
            return new ImportTransactionsResult(rows.Count, ImportedRows: 0, errors);
        }

        await using IAppTransaction appTransaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        await _transactions.AddRangeAsync(transactions, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await appTransaction.CommitAsync(cancellationToken);

        return new ImportTransactionsResult(rows.Count, transactions.Count, Array.Empty<ImportRowError>());
    }

    private async Task<FinancialTransaction?> TryBuildImportedTransactionAsync(
        ImportTransactionRow row,
        List<ImportRowError> errors,
        CancellationToken cancellationToken)
    {
        int errorCountBeforeRow = errors.Count;

        if (row.Amount is null or <= 0)
        {
            errors.Add(new ImportRowError(row.RowNumber, "Amount", "Amount must be greater than zero."));
        }

        string? currency = null;
        if (string.IsNullOrWhiteSpace(row.Currency))
        {
            errors.Add(new ImportRowError(row.RowNumber, "Currency", "Currency is required."));
        }
        else
        {
            currency = NormalizeCurrency(row.Currency);
            if (!_supportedCurrencies.Contains(currency))
            {
                errors.Add(new ImportRowError(row.RowNumber, "Currency", $"Currency '{currency}' is not supported."));
            }
        }

        if (row.OccurredAt is null)
        {
            errors.Add(new ImportRowError(row.RowNumber, "OccurredAt", "Occurred date-time is required."));
        }

        if (string.IsNullOrWhiteSpace(row.Description))
        {
            errors.Add(new ImportRowError(row.RowNumber, "Description", "Description is required."));
        }
        else if (row.Description.Length > 500)
        {
            errors.Add(new ImportRowError(row.RowNumber, "Description", "Description must have at most 500 characters."));
        }

        if (row.Direction is null)
        {
            errors.Add(new ImportRowError(row.RowNumber, "Direction", "Direction is required."));
        }

        MovementType? movementType = null;
        if (string.IsNullOrWhiteSpace(row.MovementTypeName))
        {
            errors.Add(new ImportRowError(row.RowNumber, "MovementType", "Movement type name is required."));
        }
        else if (row.Direction is not null)
        {
            movementType = await _movementTypes.FindByNameAndDirectionAsync(row.MovementTypeName, row.Direction.Value, cancellationToken);
            if (movementType is null || !movementType.IsActive)
            {
                errors.Add(new ImportRowError(row.RowNumber, "MovementType", "Movement type was not found for the informed direction."));
            }
        }

        if (errors.Count > errorCountBeforeRow)
        {
            return null;
        }

        return FinancialTransaction.Create(
            row.Amount!.Value,
            currency!,
            BusinessTime.Normalize(row.OccurredAt!.Value),
            row.Description!,
            movementType!.Id,
            BusinessTime.Now());
    }

    private async Task<MovementType> GetActiveMovementTypeAsync(Guid movementTypeId, CancellationToken cancellationToken)
    {
        MovementType movementType = await _movementTypes.GetByIdAsync(movementTypeId, cancellationToken)
            ?? throw new NotFoundException("Movement type was not found.");

        if (!movementType.IsActive)
        {
            throw new ConflictException("Movement type is inactive.");
        }

        return movementType;
    }

    private string NormalizeAndValidateCurrency(string currency)
    {
        string normalizedCurrency = NormalizeCurrency(currency);

        if (!_supportedCurrencies.Contains(normalizedCurrency))
        {
            throw new ValidationFailureException(new Dictionary<string, string[]>
            {
                ["Currency"] = [$"Currency '{normalizedCurrency}' is not supported."]
            });
        }

        return normalizedCurrency;
    }

    private static string NormalizeCurrency(string currency)
    {
        return currency.Trim().ToUpperInvariant();
    }

    private static TransactionResponse Map(FinancialTransaction transaction, MovementType movementType)
    {
        return new TransactionResponse(
            transaction.Id,
            transaction.Amount,
            transaction.Currency,
            transaction.OccurredAt,
            transaction.Description,
            movementType.Id,
            movementType.Name,
            movementType.Direction,
            transaction.CreatedAt);
    }

    private static CurrencyBalanceResponse BuildCurrencyBalance(
        string currency,
        IEnumerable<FinancialTransaction> transactions,
        BalanceGroupPeriod groupPeriod)
    {
        FinancialTransaction[] transactionArray = transactions.ToArray();
        decimal totalIncome = transactionArray
            .Where(transaction => transaction.MovementType!.Direction == MovementDirection.Income)
            .Sum(transaction => transaction.Amount);
        decimal totalExpense = transactionArray
            .Where(transaction => transaction.MovementType!.Direction == MovementDirection.Expense)
            .Sum(transaction => transaction.Amount);

        BalanceBucketResponse[] buckets = transactionArray
            .GroupBy(transaction => GetPeriodStart(transaction.OccurredAt, groupPeriod))
            .OrderBy(group => group.Key)
            .Select(group => BuildBucket(group.Key, group, groupPeriod))
            .ToArray();

        return new CurrencyBalanceResponse(currency, totalIncome, totalExpense, totalIncome - totalExpense, buckets);
    }

    private static BalanceBucketResponse BuildBucket(
        DateTimeOffset periodStart,
        IEnumerable<FinancialTransaction> transactions,
        BalanceGroupPeriod groupPeriod)
    {
        FinancialTransaction[] transactionArray = transactions.ToArray();
        decimal totalIncome = transactionArray
            .Where(transaction => transaction.MovementType!.Direction == MovementDirection.Income)
            .Sum(transaction => transaction.Amount);
        decimal totalExpense = transactionArray
            .Where(transaction => transaction.MovementType!.Direction == MovementDirection.Expense)
            .Sum(transaction => transaction.Amount);

        return new BalanceBucketResponse(
            periodStart,
            GetNextPeriodStart(periodStart, groupPeriod).AddTicks(-1),
            totalIncome,
            totalExpense,
            totalIncome - totalExpense);
    }

    private static DateTimeOffset GetPeriodStart(DateTimeOffset value, BalanceGroupPeriod groupPeriod)
    {
        DateTimeOffset normalized = BusinessTime.Normalize(value);

        return groupPeriod switch
        {
            BalanceGroupPeriod.Day => new DateTimeOffset(normalized.Year, normalized.Month, normalized.Day, 0, 0, 0, BusinessTime.FixedOffset),
            BalanceGroupPeriod.Week => GetWeekStart(normalized),
            BalanceGroupPeriod.Month => new DateTimeOffset(normalized.Year, normalized.Month, 1, 0, 0, 0, BusinessTime.FixedOffset),
            BalanceGroupPeriod.Year => new DateTimeOffset(normalized.Year, 1, 1, 0, 0, 0, BusinessTime.FixedOffset),
            _ => throw new ArgumentOutOfRangeException(nameof(groupPeriod), groupPeriod, null)
        };
    }

    private static DateTimeOffset GetWeekStart(DateTimeOffset normalized)
    {
        int daysFromMonday = ((int)normalized.DayOfWeek + 6) % 7;
        DateTimeOffset dayStart = new(normalized.Year, normalized.Month, normalized.Day, 0, 0, 0, BusinessTime.FixedOffset);
        return dayStart.AddDays(-daysFromMonday);
    }

    private static DateTimeOffset GetNextPeriodStart(DateTimeOffset periodStart, BalanceGroupPeriod groupPeriod)
    {
        return groupPeriod switch
        {
            BalanceGroupPeriod.Day => periodStart.AddDays(1),
            BalanceGroupPeriod.Week => periodStart.AddDays(7),
            BalanceGroupPeriod.Month => periodStart.AddMonths(1),
            BalanceGroupPeriod.Year => periodStart.AddYears(1),
            _ => throw new ArgumentOutOfRangeException(nameof(groupPeriod), groupPeriod, null)
        };
    }
}
