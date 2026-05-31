using HeroSavings.Application.Abstractions;
using HeroSavings.Infrastructure.Import;
using HeroSavings.Infrastructure.Persistence;
using HeroSavings.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HeroSavings.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not configured.");

        services.AddDbContext<HeroSavingsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IMovementTypeRepository, MovementTypeRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IExcelTransactionReader, ExcelTransactionReader>();

        return services;
    }
}
