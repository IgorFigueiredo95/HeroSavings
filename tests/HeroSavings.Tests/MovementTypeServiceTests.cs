using FluentAssertions;
using HeroSavings.Application.Common;
using HeroSavings.Application.MovementTypes;
using HeroSavings.Application.Transactions;
using HeroSavings.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HeroSavings.Tests;

public sealed class MovementTypeServiceTests
{
    [Fact]
    public async Task CreateAsync_rejects_duplicate_name_with_same_direction()
    {
        ServiceFactory factory = ServiceFactory.Create();

        await factory.MovementTypes.CreateAsync(new CreateMovementTypeRequest("Salary", MovementDirection.Income), CancellationToken.None);

        Func<Task> act = () => factory.MovementTypes.CreateAsync(
            new CreateMovementTypeRequest(" salary ", MovementDirection.Income),
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task CreateAsync_allows_same_name_with_different_direction()
    {
        ServiceFactory factory = ServiceFactory.Create();

        await factory.MovementTypes.CreateAsync(new CreateMovementTypeRequest("Transfer", MovementDirection.Income), CancellationToken.None);
        await factory.MovementTypes.CreateAsync(new CreateMovementTypeRequest("Transfer", MovementDirection.Expense), CancellationToken.None);

        int count = await factory.DbContext.MovementTypes.CountAsync();
        count.Should().Be(2);
    }

    [Fact]
    public async Task DeleteAsync_blocks_movement_type_used_by_transaction()
    {
        ServiceFactory factory = ServiceFactory.Create("BRL");
        MovementTypeResponse movementType = await factory.MovementTypes.CreateAsync(
            new CreateMovementTypeRequest("Fuel", MovementDirection.Expense),
            CancellationToken.None);

        await factory.Transactions.CreateAsync(
            new CreateTransactionRequest(100m, "BRL", new DateTimeOffset(2026, 5, 1, 10, 0, 0, TimeSpan.FromHours(-3)), "Gas station", movementType.Id),
            CancellationToken.None);

        Func<Task> act = () => factory.MovementTypes.DeleteAsync(movementType.Id, CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }
}
