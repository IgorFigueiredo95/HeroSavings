using FluentAssertions;
using HeroSavings.Application.Common;
using HeroSavings.Application.Import;
using HeroSavings.Application.MovementTypes;
using HeroSavings.Application.Transactions;
using HeroSavings.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HeroSavings.Tests;

public sealed class TransactionServiceTests
{
    [Fact]
    public async Task CreateAsync_rejects_unsupported_currency()
    {
        ServiceFactory factory = ServiceFactory.Create("BRL");
        MovementTypeResponse movementType = await factory.MovementTypes.CreateAsync(
            new CreateMovementTypeRequest("Salary", MovementDirection.Income),
            CancellationToken.None);

        Func<Task> act = () => factory.Transactions.CreateAsync(
            new CreateTransactionRequest(1000m, "USD", new DateTimeOffset(2026, 5, 1, 8, 0, 0, TimeSpan.FromHours(-3)), "Paycheck", movementType.Id),
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationFailureException>();
    }

    [Fact]
    public async Task GetBalanceAsync_returns_totals_grouped_by_currency()
    {
        ServiceFactory factory = ServiceFactory.Create("BRL", "USD");
        MovementTypeResponse salary = await factory.MovementTypes.CreateAsync(
            new CreateMovementTypeRequest("Salary", MovementDirection.Income),
            CancellationToken.None);
        MovementTypeResponse groceries = await factory.MovementTypes.CreateAsync(
            new CreateMovementTypeRequest("Groceries", MovementDirection.Expense),
            CancellationToken.None);

        await factory.Transactions.CreateAsync(
            new CreateTransactionRequest(1000m, "BRL", new DateTimeOffset(2026, 5, 1, 8, 0, 0, TimeSpan.FromHours(-3)), "Monthly salary", salary.Id),
            CancellationToken.None);
        await factory.Transactions.CreateAsync(
            new CreateTransactionRequest(250m, "BRL", new DateTimeOffset(2026, 5, 2, 18, 0, 0, TimeSpan.FromHours(-3)), "Market", groceries.Id),
            CancellationToken.None);
        await factory.Transactions.CreateAsync(
            new CreateTransactionRequest(200m, "USD", new DateTimeOffset(2026, 5, 3, 9, 0, 0, TimeSpan.FromHours(-3)), "Side project", salary.Id),
            CancellationToken.None);

        BalanceResponse balance = await factory.Transactions.GetBalanceAsync(
            new BalanceQuery(
                new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.FromHours(-3)),
                new DateTimeOffset(2026, 5, 31, 23, 59, 59, TimeSpan.FromHours(-3)),
                BalanceGroupPeriod.Month,
                Currency: null),
            CancellationToken.None);

        balance.Items.Should().HaveCount(2);
        balance.Items.Single(item => item.Currency == "BRL").NetBalance.Should().Be(750m);
        balance.Items.Single(item => item.Currency == "USD").NetBalance.Should().Be(200m);
    }

    [Fact]
    public async Task ImportAsync_rejects_all_rows_when_any_row_is_invalid()
    {
        ServiceFactory factory = ServiceFactory.Create("BRL");
        await factory.MovementTypes.CreateAsync(new CreateMovementTypeRequest("Salary", MovementDirection.Income), CancellationToken.None);

        factory.ExcelReader.Rows = new[]
        {
            new ImportTransactionRow(
                RowNumber: 2,
                Amount: 1000m,
                Currency: "BRL",
                OccurredAt: new DateTimeOffset(2026, 5, 1, 8, 0, 0, TimeSpan.FromHours(-3)),
                Description: "Monthly salary",
                Direction: MovementDirection.Income,
                MovementTypeName: "Salary"),
            new ImportTransactionRow(
                RowNumber: 3,
                Amount: -10m,
                Currency: "BRL",
                OccurredAt: new DateTimeOffset(2026, 5, 2, 8, 0, 0, TimeSpan.FromHours(-3)),
                Description: "Invalid row",
                Direction: MovementDirection.Expense,
                MovementTypeName: "Unknown")
        };

        ImportTransactionsResult result = await factory.Transactions.ImportAsync(Stream.Null, CancellationToken.None);

        result.ImportedRows.Should().Be(0);
        result.Errors.Should().NotBeEmpty();
        int persistedTransactions = await factory.DbContext.Transactions.CountAsync();
        persistedTransactions.Should().Be(0);
    }
}
