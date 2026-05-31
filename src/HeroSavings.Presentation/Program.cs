using FluentValidation;
using HeroSavings.Application.Common;
using HeroSavings.Application.MovementTypes;
using HeroSavings.Application.Transactions;
using HeroSavings.Infrastructure;
using HeroSavings.Infrastructure.Persistence;
using HeroSavings.Presentation.Middleware;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton(_ =>
{
    SupportedCurrencyOptions options = new();
    builder.Configuration.GetSection(SupportedCurrencyOptions.SectionName).Bind(options);
    return options;
});

builder.Services.AddValidatorsFromAssemblyContaining<CreateTransactionRequestValidator>();
builder.Services.AddScoped<IMovementTypeService, MovementTypeService>();
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    HeroSavingsDbContext dbContext = scope.ServiceProvider.GetRequiredService<HeroSavingsDbContext>();
    dbContext.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
