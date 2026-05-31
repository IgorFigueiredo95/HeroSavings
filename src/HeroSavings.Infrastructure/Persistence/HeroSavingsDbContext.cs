using HeroSavings.Domain.Entities;
using HeroSavings.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HeroSavings.Infrastructure.Persistence;

public sealed class HeroSavingsDbContext : DbContext
{
    private static readonly UtcDateTimeOffsetConverter UtcDateTimeOffsetConverter = new();

    public HeroSavingsDbContext(DbContextOptions<HeroSavingsDbContext> options)
        : base(options)
    {
    }

    public DbSet<MovementType> MovementTypes => Set<MovementType>();

    public DbSet<FinancialTransaction> Transactions => Set<FinancialTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureMovementType(modelBuilder);
        ConfigureFinancialTransaction(modelBuilder);
    }

    private static void ConfigureMovementType(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovementType>(entity =>
        {
            entity.ToTable("movement_types");
            entity.HasKey(movementType => movementType.Id);

            entity.Property(movementType => movementType.Id)
                .HasColumnName("id");

            entity.Property(movementType => movementType.Name)
                .HasColumnName("name")
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(movementType => movementType.Direction)
                .HasColumnName("direction")
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(movementType => movementType.IsActive)
                .HasColumnName("is_active")
                .IsRequired();

            entity.Property(movementType => movementType.CreatedAt)
                .HasConversion(UtcDateTimeOffsetConverter)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone");

            entity.HasIndex(movementType => new { movementType.Name, movementType.Direction })
                .IsUnique();
        });
    }

    private static void ConfigureFinancialTransaction(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FinancialTransaction>(entity =>
        {
            entity.ToTable("transactions");
            entity.HasKey(transaction => transaction.Id);

            entity.Property(transaction => transaction.Id)
                .HasColumnName("id");

            entity.Property(transaction => transaction.Amount)
                .HasColumnName("amount")
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(transaction => transaction.Currency)
                .HasColumnName("currency")
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(transaction => transaction.OccurredAt)
                .HasConversion(UtcDateTimeOffsetConverter)
                .HasColumnName("occurred_at")
                .HasColumnType("timestamp with time zone");

            entity.Property(transaction => transaction.Description)
                .HasColumnName("description")
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(transaction => transaction.MovementTypeId)
                .HasColumnName("movement_type_id")
                .IsRequired();

            entity.Property(transaction => transaction.CreatedAt)
                .HasConversion(UtcDateTimeOffsetConverter)
                .HasColumnName("created_at")
                .HasColumnType("timestamp with time zone");

            entity.HasOne(transaction => transaction.MovementType)
                .WithMany()
                .HasForeignKey(transaction => transaction.MovementTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(transaction => transaction.OccurredAt);
            entity.HasIndex(transaction => transaction.Currency);
            entity.HasIndex(transaction => transaction.MovementTypeId);
        });
    }
}
