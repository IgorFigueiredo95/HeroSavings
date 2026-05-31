using HeroSavings.Application.Abstractions;
using HeroSavings.Application.Common;
using HeroSavings.Application.Import;
using HeroSavings.Application.MovementTypes;
using HeroSavings.Application.Transactions;
using HeroSavings.Infrastructure.Persistence;
using HeroSavings.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace HeroSavings.Tests;

internal sealed class ServiceFactory
{
    private ServiceFactory(
        HeroSavingsDbContext dbContext,
        MovementTypeService movementTypeService,
        TransactionService transactionService,
        FakeExcelTransactionReader excelReader)
    {
        DbContext = dbContext;
        MovementTypes = movementTypeService;
        Transactions = transactionService;
        ExcelReader = excelReader;
    }

    public HeroSavingsDbContext DbContext { get; }

    public MovementTypeService MovementTypes { get; }

    public TransactionService Transactions { get; }

    public FakeExcelTransactionReader ExcelReader { get; }

    public static ServiceFactory Create(params string[] supportedCurrencies)
    {
        DbContextOptions<HeroSavingsDbContext> options = new DbContextOptionsBuilder<HeroSavingsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        HeroSavingsDbContext dbContext = new(options);
        MovementTypeRepository movementTypeRepository = new(dbContext);
        TransactionRepository transactionRepository = new(dbContext);
        EfUnitOfWork unitOfWork = new(dbContext);
        FakeExcelTransactionReader excelReader = new();
        SupportedCurrencyOptions currencyOptions = new()
        {
            Values = supportedCurrencies.Length == 0 ? ["BRL"] : supportedCurrencies
        };

        MovementTypeService movementTypeService = new(
            movementTypeRepository,
            transactionRepository,
            unitOfWork,
            new CreateMovementTypeRequestValidator(),
            new UpdateMovementTypeRequestValidator());

        TransactionService transactionService = new(
            transactionRepository,
            movementTypeRepository,
            excelReader,
            unitOfWork,
            new CreateTransactionRequestValidator(),
            new UpdateTransactionRequestValidator(),
            new TransactionQueryValidator(),
            new BalanceQueryValidator(),
            currencyOptions);

        return new ServiceFactory(dbContext, movementTypeService, transactionService, excelReader);
    }
}

internal sealed class FakeExcelTransactionReader : IExcelTransactionReader
{
    public IReadOnlyCollection<ImportTransactionRow> Rows { get; set; } = Array.Empty<ImportTransactionRow>();

    public Task<IReadOnlyCollection<ImportTransactionRow>> ReadAsync(Stream file, CancellationToken cancellationToken)
    {
        return Task.FromResult(Rows);
    }
}
