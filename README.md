# HeroSavings

HeroSavings is a versioned ASP.NET Core API for single-user personal finance tracking.

## Stack

- .NET 9 in this workspace, because SDK `9.0.304` is the installed SDK
- ASP.NET Core Web API
- Clean Architecture projects under `src`
- Entity Framework Core with PostgreSQL
- ExcelDataReader for Excel imports
- FluentValidation for input validation
- Swagger UI for API documentation
- xUnit and FluentAssertions for tests

## Projects

- `HeroSavings.Domain`: domain entities and enums
- `HeroSavings.Application`: use cases, DTOs, validation, repository contracts
- `HeroSavings.Infrastructure`: EF Core, PostgreSQL repositories, Excel reader
- `HeroSavings.Presentation`: API controllers, Swagger, error handling
- `HeroSavings.Tests`: focused automated tests

## Configuration

The API reads PostgreSQL and currency configuration from `appsettings.json`.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=heroesavings;Username=postgres;Password=postgres"
  },
  "SupportedCurrencies": {
    "Values": [ "BRL", "USD", "EUR" ]
  }
}
```

Only configured currency codes are accepted by transaction creation, update, and Excel import.

## API Version

All endpoints are under `/api/v1`.

- `POST /api/v1/movement-types`
- `PUT /api/v1/movement-types/{id}`
- `DELETE /api/v1/movement-types/{id}`
- `GET /api/v1/movement-types`
- `POST /api/v1/transactions`
- `PUT /api/v1/transactions/{id}`
- `DELETE /api/v1/transactions/{id}`
- `GET /api/v1/transactions`
- `POST /api/v1/transactions/import`
- `GET /api/v1/summaries/balance`

## Excel Import

The first worksheet must include these headers:

- `Amount`
- `Currency`
- `OccurredAt`
- `Description`
- `Direction`
- `MovementType`

Import is all-or-nothing. If any row is invalid, no transaction is persisted and the API returns row-level errors.

## Time And Currency Rules

- Transaction date-time values are normalized using a fixed `-03:00` offset.
- Summaries use calendar grouping by day, week, month, or year.
- Mixed-currency summaries return one grouped total per currency.
- The API does not perform currency conversion in v1.

## Local Commands

Restore and build:

```powershell
dotnet restore HeroSavings.sln
dotnet build HeroSavings.sln
```

Run tests:

```powershell
dotnet test HeroSavings.sln
```

Run the API:

```powershell
dotnet run --project src/HeroSavings.Presentation/HeroSavings.Presentation.csproj
```

Swagger UI is available at `/swagger` in development.
