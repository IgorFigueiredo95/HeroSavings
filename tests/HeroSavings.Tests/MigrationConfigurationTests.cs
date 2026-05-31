using FluentAssertions;
using HeroSavings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HeroSavings.Tests;

public sealed class MigrationConfigurationTests
{
    [Fact]
    public void DbContext_exposes_initial_migration_from_infrastructure_assembly()
    {
        DbContextOptions<HeroSavingsDbContext> options = new DbContextOptionsBuilder<HeroSavingsDbContext>()
            .UseNpgsql("Host=localhost;Database=heroesavings;Username=postgres;Password=postgres")
            .Options;

        using HeroSavingsDbContext dbContext = new(options);

        dbContext.Database.GetMigrations().Should().Contain("20260527190000_InitialCreate");
    }
}
