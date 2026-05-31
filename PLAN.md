# HeroSavings Implementation Plan

## 1. Objective

Build a C# Web API for personal finance management focused on:

- Recording income entries
- Recording expense entries
- Listing transactions with filters
- Importing transactions in bulk from Excel
- Aggregating balances by configurable periods

The API will be designed for future web and mobile clients, documented with Swagger, backed by PostgreSQL, and organized using Clean Architecture.

## 2. Scope Interpreted From `IDEA.md`

### In scope

- REST API for transaction management
- Persistence in PostgreSQL
- Income and expense registration
- Transaction categorization by type
- Querying transactions with filters
- Balance and summary calculations over periods
- Excel import for bulk transaction creation
- Automated tests for features and input validation
- Swagger/OpenAPI documentation

### Out of scope for the first implementation unless confirmed otherwise

- Authentication and authorization in v1
- Full multi-user support in v1
- Currency conversion
- Recurring transactions
- Transaction editing history / audit trail
- File storage beyond the uploaded Excel import file lifecycle
- Frontend web or mobile application
- BI dashboards or chart rendering

## 3. Domain Proposal

### Core concepts

- `Transaction`
  - Represents one financial movement
  - Fields:
    - `Id`
    - `Amount`
    - `Currency`
    - `OccurredOn`
    - `Description`
    - `MovementTypeId`
    - `CreatedAt`

- `MovementType`
  - Represents a predefined catalog entry for classifying transactions
  - Fields:
    - `Id`
    - `Name`
    - `Direction` (`Income` or `Expense`)
    - `IsActive`
    - `CreatedAt`

- `Owner` boundary placeholder
  - v1 will operate as single-user
  - The design should still preserve a clear ownership boundary so a future `UserId` can be introduced with minimal domain and persistence churn

### Important design decision

Use a single `Transaction` entity plus a separate `MovementType` catalog instead of separate income/expense entities.

Reason:
- It simplifies querying, aggregation, filtering, import, update, delete, and persistence.
- It supports your requirement for customizable predefined types.
- The movement direction remains an explicit business dimension and must match the selected movement type.

### Interpretation of `MovementType`

`MovementType` is the business classification of a transaction, not the transaction direction itself.

Interpretation:

- Direction answers: `Is this money entering or leaving?`
- Movement type answers: `What kind of income or expense is this?`

Examples of `MovementType` names under this interpretation:

- Income:
  - `Salary`
  - `Dividends`
  - `Interest`
  - `Freelance`
  - `Refund Received`
- Expense:
  - `Rent`
  - `Groceries`
  - `Fuel`
  - `Utilities`
  - `Restaurant`

Important implication:

- A movement type belongs to exactly one direction
- The same name does not need to exist in both directions
- Name uniqueness should be constrained by direction

## 4. Proposed Architecture

Clean Architecture split into four layers:

### `Domain`

- Entities
- Value objects if needed
- Enums
- Domain validation rules
- Domain exceptions
- Ownership-ready abstractions where appropriate so future multi-user support does not leak through the whole codebase

### `Application`

- Use cases / commands / queries
- DTOs
- Validators
- Interfaces for repositories and services
- Import orchestration
- Balance calculation logic

### `Infrastructure`

- Entity Framework Core with PostgreSQL provider
- Repository implementations
- Database context
- Migrations
- Excel import reader implementation
- Swagger and dependency wiring support if needed

### `Presentation`

- ASP.NET Core Web API
- Controllers or minimal APIs
- Request/response contracts
- Swagger configuration
- Global exception handling

## 5. Proposed Technical Stack

- `.NET 8` (current LTS)
- `ASP.NET Core Web API`
- `Entity Framework Core`
- `Npgsql.EntityFrameworkCore.PostgreSQL`
- `FluentValidation` for request validation
- `Swashbuckle.AspNetCore` for Swagger
- Excel library:
  - `ExcelDataReader` for Excel import parsing
- Testing:
  - `xUnit`
  - `FluentAssertions`
  - `Testcontainers for .NET` or PostgreSQL integration test strategy

## 6. Functional Breakdown

### Feature 1. Create transaction

Deliver endpoints to create a single financial transaction with:

- Amount
- Currency
- Occurred date-time
- Description
- `MovementTypeId`

Validation rules:

- Amount must be greater than zero
- Currency is required
- Date-time must be valid
- Description is required with sensible max length
- Movement type must exist and be active
- Movement direction compatibility must be enforced by the selected movement type

Currency design in v1:

- Store currency on each transaction even if the initial use case is mostly BRL
- Use ISO 4217-style codes such as `BRL`, `USD`, `EUR`
- Restrict accepted currencies to a supported list defined in configuration
- Load the supported currency list from application configuration files
- Summary calculations in v1 should only aggregate safely within the same currency unless a conversion strategy is introduced later

### Feature 2. Update transaction

Deliver endpoint to update a registered transaction with the same validation rules used on creation.

Additional rules:

- Target transaction must exist
- Update must preserve referential integrity with movement type catalog

### Feature 3. Delete transaction

Deliver endpoint to delete a registered transaction.

Additional rules:

- Target transaction must exist
- Deletion behavior should be explicit and simple in v1
- Hard delete is acceptable unless a future audit requirement appears

### Feature 4. List transactions with filters

Support listing with optional filters:

- Date range
- Exact or min/max amount
- Description text search
- Movement type
- Direction
- Pagination
- Sorting

### Feature 5. Movement type catalog management

Support CRUD for transaction classification types.

Suggested capabilities:

- Create movement type
- Update movement type
- Delete movement type
- List movement types

Validation rules:

- Name is required
- Direction is required
- Duplicate names should be rejected within the same direction according to chosen normalization rules
- Deletion should be blocked when the movement type is referenced by existing transactions

### Feature 6. Balance / summary endpoints

Support aggregate results such as:

- Total income
- Total expense
- Net balance
- Grouping by period

Calendar grouping options:

- Day
- Week
- Month
- Year

Suggested endpoint behavior:

- Accept date range
- Accept grouping period
- Accept currency filter
- Group by calendar buckets in GMT-3
- Return totals and grouped breakdown
- When multiple currencies exist in the selected range, return grouped totals per currency

### Feature 7. Excel bulk import

Allow upload of an Excel file and convert rows into transactions.

Planned import behavior:

- Validate headers
- Validate each row independently
- Reject the whole import if any row is invalid
- Execute inside a transaction so partial persistence cannot happen
- Return import summary:
  - Total rows
  - Imported rows when successful
  - Rejected rows when failed
  - Per-row validation errors

Expected import columns:

- Amount
- Currency
- Occurred date-time
- Description
- Direction
- Movement type name

Import resolution rule:

- The import flow will resolve the movement type by `name + direction`
- If the informed movement type does not exist, the whole import must be rejected
- The informed direction must match the configured direction of the resolved movement type

### Feature 8. Swagger documentation

Document:

- Request payloads
- Response contracts
- Validation errors
- Example requests
- File upload flow for Excel import

## 7. Proposed API Surface

### Transactions

- `POST /api/v1/transactions`
- `PUT /api/v1/transactions/{id}`
- `DELETE /api/v1/transactions/{id}`
- `GET /api/v1/transactions`
- `POST /api/v1/transactions/import`

### Summaries

- `GET /api/v1/summaries/balance`

### Movement types

- `POST /api/v1/movement-types`
- `PUT /api/v1/movement-types/{id}`
- `DELETE /api/v1/movement-types/{id}`
- `GET /api/v1/movement-types`

## 8. Data Model Proposal

### Table: `transactions`

- `id` UUID primary key
- `amount` numeric(18,2)
- `currency` varchar(3)
- `occurred_at` timestamp with time zone
- `description` varchar
- `movement_type_id` UUID foreign key
- `created_at` timestamp with time zone
- future-ready nullable or shadowable ownership boundary to simplify adding a `user_id` later

### Table: `movement_types`

- `id` UUID primary key
- `name` varchar
- `direction` smallint or varchar
- `is_active` boolean
- `created_at` timestamp with time zone

Indexes to consider:

- `occurred_at`
- `currency`
- `movement_type_id`
- `direction` on `movement_types`
- composite uniqueness rule on `movement_types` for `name + direction`
- composite index for common filter combinations if needed later

### Time zone strategy

- API requests will receive date-time values interpreted with a fixed `-03:00` offset
- Persistence will use `timestamp with time zone`
- Application logic will normalize and aggregate using the fixed `-03:00` business offset
- No timezone-region rules such as `America/Sao_Paulo` will be used in v1

This avoids ambiguity in summaries and import behavior.

### Currency configuration strategy

- Supported currencies will be defined in configuration, such as `appsettings.json`
- The application layer will validate transaction requests and import rows against this configured list
- Currency codes should be normalized before validation, for example uppercase trimming
- Unsupported currencies must produce validation errors with clear messages
- This allows adding or removing supported currencies without changing domain or persistence code

## 9. Validation and Error Strategy

- Centralized request validation
- Standard error response format
- Clear validation errors for API consumers
- Import endpoint should report row-level failures

Suggested error groups:

- Validation errors
- Resource not found
- Import format errors
- Unexpected server errors

## 10. Testing Strategy

### Unit tests

- Domain validation rules
- Use case logic
- Balance calculation behavior
- Filter handling
- Import row mapping and validation

### Integration tests

- Transaction creation endpoint
- Transaction update endpoint
- Transaction delete endpoint
- Transaction listing endpoint
- Movement type CRUD endpoints
- Summary endpoint
- Excel import endpoint
- Database persistence behavior

### Minimum quality gate

- Each feature implemented with automated tests covering:
  - Happy path
  - Input validation failures
  - Relevant edge cases

## 11. Suggested Delivery Phases

### Phase 1. Solution bootstrap

- Create solution structure following Clean Architecture
- Configure API project
- Add PostgreSQL and EF Core dependencies
- Configure Swagger
- Set up test projects

### Phase 2. Core domain and persistence

- Implement `Transaction` domain model
- Implement `MovementType` domain model
- Configure EF Core mappings
- Create first migration
- Configure database connection

### Phase 3. Single transaction creation

- Implement create command/use case
- Add validation
- Expose `POST /api/transactions`
- Add unit and integration tests

### Phase 4. Transaction update and delete

- Implement update and delete use cases
- Expose `PUT /api/transactions/{id}`
- Expose `DELETE /api/transactions/{id}`
- Add tests

### Phase 5. Movement type catalog

- Implement movement type CRUD
- Enforce rules for duplicates and deletion constraints
- Expose movement type endpoints
- Add tests

### Phase 6. Transaction listing

- Implement filtered query use case
- Add pagination and sorting
- Expose `GET /api/transactions`
- Add tests

### Phase 7. Balance summaries

- Implement aggregate query logic
- Expose `GET /api/summaries/balance`
- Add tests for period grouping and totals

### Phase 8. Excel import

- Implement file parsing and row validation
- Wrap import in a database transaction
- Expose `POST /api/transactions/import`
- Return import report
- Add tests for valid and invalid files

### Phase 9. Final hardening

- Improve Swagger examples
- Review error handling
- Review naming and English domain terms
- Add important Portuguese comments only where the reason is not obvious

## 12. Code Conventions From The Idea

- Domain names, classes, endpoints, and business terms in English
- Important comments in Portuguese
- Comments should explain why, not what

This should be applied sparingly. Most code should remain self-explanatory.

## 13. Risks and Design Choices To Confirm

### Resolved decisions

- v1 is single-user, but the design should remain ready for future multi-user expansion with limited base-code changes
- Transactions must already carry currency to support future expansion beyond v1
- Movement classification will use a predefined customizable catalog managed by specific endpoints
- Movement type names must be unique within each direction
- Movement type deletion is blocked when referenced by transactions
- Excel import will use `ExcelDataReader`
- Excel import must be all-or-nothing
- Transactions must store date-time normalized to a fixed `-03:00` offset
- Summaries must use calendar grouping
- Summaries must return grouped totals per currency when multiple currencies are present
- Accepted currencies must come from a configurable supported-currency list
- Update and delete are included in v1
- API transaction create/update will accept `MovementTypeId`
- Excel import will accept movement type name plus direction and resolve it internally
- API endpoints must be versioned under `v1`

## 14. Recommended Assumptions If Not Changed

If you approve proceeding with sensible defaults, the recommended baseline is:

- Single user for the first version
- No authentication in v1
- One `Transaction` entity linked to a `MovementType` catalog
- Future user ownership boundary kept isolated for later expansion
- Currency is stored per transaction using codes validated against a configured supported list
- Transaction date stored as date-time normalized to a fixed `-03:00` offset
- Import is transactional and all-or-nothing
- Summary endpoint accepts date range plus calendar grouping by day/week/month/year
- Update and delete endpoints are part of v1

## 15. Planned Deliverables

- Clean Architecture solution in C#
- PostgreSQL persistence
- Swagger-documented API
- Automated tests per feature
- Excel import support
- Versioned `v1` endpoints
- Movement type management endpoints
- Full transaction CRUD
- `README.md` with local run instructions

## 16. Next Step Before Coding

The plan is now sufficiently defined to start implementation.
