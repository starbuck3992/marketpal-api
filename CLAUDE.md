# MarketPal API — Architecture Guide

## What This Project Is

A SaaS stock market data aggregator API built with .NET 10. It ingests bulk data from Financial Modeling Prep (FMP) into a PostgreSQL database and exposes it via a REST API. The frontend (separate repo: `marketpal-web`) is a Nuxt/Vue app.

---

## Solution Structure

```
src/
  MarketPal.Domain/          # Entities, no dependencies
  MarketPal.Application/     # Use cases, interfaces, DTOs — no EF Core, no HTTP
  MarketPal.Infrastructure/  # EF Core, repositories, FMP HTTP client
  MarketPal.Api/             # ASP.NET Core minimal API, DI wiring, endpoints

tests/
  MarketPal.Domain.Tests/
  MarketPal.Application.Tests/
  MarketPal.Integration.Tests/
```

Dependency direction: `Api → Infrastructure → Application → Domain`
`Application` must never reference `Infrastructure`. `Domain` has no references.

---

## Architecture: Clean Architecture + lightweight CQRS

### Layer rules

**Domain** (`MarketPal.Domain`)
- Plain C# entities inheriting `BaseEntity` (Id, CreatedAt, UpdatedAt)
- No EF Core attributes, no business logic methods yet
- Entities live in folders by schema: `Market/`, `Financials/`, etc.

**Application** (`MarketPal.Application`)
- One folder per feature: `DataImport/`, `Market/`, etc.
- CQRS with MediatR: each operation is a `record` implementing `IRequest<T>`
- Handler in same folder as query/command
- Interfaces for everything Infrastructure provides: `IStockRepository`, `IFmpClient`, etc.
- DTOs live in `Common/Models/` — never expose domain entities directly
- No EF Core. No HttpClient. No infrastructure concerns whatsoever.

**Infrastructure** (`MarketPal.Infrastructure`)
- EF Core `AppDbContext` with `ApplyConfigurationsFromAssembly`
- Entity configurations in `Persistence/Configurations/{Schema}/`
- Repositories implement Application interfaces, return domain entities
- External API clients in `ExternalApis/{ProviderName}/`
- Migrations in `Persistence/Migrations/`
- DI registration in `DependencyInjection.cs`

**Api** (`MarketPal.Api`)
- Minimal API endpoints only — no business logic
- Receives request → sends MediatR command/query → returns result
- CORS configured via `Cors__AllowedOrigins__0` env var (double underscore = nested config)
- Scalar API reference available at `/scalar/v1` in Development

---

## CQRS Pattern

Every operation follows this structure:

```
Application/{Feature}/Commands/{OperationName}/
  {OperationName}Command.cs      # public record FooCommand(...) : IRequest;
  {OperationName}Handler.cs      # public class FooHandler(IDep dep) : IRequestHandler<FooCommand>

Application/{Feature}/Queries/{OperationName}/
  {OperationName}Query.cs        # public record FooQuery(...) : IRequest<FooDto?>;
  {OperationName}Handler.cs
```

Handlers use **primary constructor injection**. Keep handlers thin — orchestrate, don't implement.

---

## Repository Pattern

- Interfaces in `Application/Common/Interfaces/` — named `I{Entity}Repository`
- Base: `RepositoryBase` in Infrastructure handles common EF operations
- Repositories return domain entities, not EF proxies or DTOs
- Mapping from entity → DTO happens in the handler, not the repository
- For queries that only need a few fields, repositories can use projection (`.Select()`) to avoid loading unused data — but still return typed results, not anonymous types

---

## Database

**PostgreSQL** (Cloud SQL, us-central1). Schema-per-domain:

| Schema | Purpose |
|--------|---------|
| `market` | stocks, stock_quotes, company_profiles |
| `financials` | income statements, balance sheets (planned) |
| `news` | articles, sentiment (planned) |
| `portfolio` | user portfolios (planned) |
| `watchlist` | user watchlists (planned) |
| `auth` | identity tables (planned) |

All entity configurations must set `ToTable("table_name", "schema_name")`.
Use `HasPrecision` for all decimal columns. Use `HasMaxLength` on all strings.

**Migrations**: run from solution root:
```bash
dotnet ef migrations add MigrationName \
  --project src/MarketPal.Infrastructure \
  --startup-project src/MarketPal.Api
```

---

## External Data: Financial Modeling Prep (FMP)

- Bulk profile endpoint returns **CSV** (not JSON) — use CsvHelper for parsing
- Some numeric fields arrive in scientific notation (e.g. `4.44e-16`) — always parse decimals with `NumberStyles.Float`
- FMP CSV headers are lowercased for matching: `PrepareHeaderForMatch = args => args.Header.ToLower()`
- Internal response DTOs live in the same file as the client (`FmpClient.cs`) and are `internal`
- Base URL configured via `Fmp:BaseUrl` in appsettings, API key via `Fmp:ApiKey` (gitignored in Development)

---

## API Endpoints (current)

| Method | Path | Description |
|--------|------|-------------|
| GET | `/health` | Health check |
| GET | `/stocks/{ticker}` | Single stock — full detail (Stock + Quote + Profile) |
| GET | `/stocks/search?query=` | Search by ticker or name, min 2 chars, returns 20 results |
| POST | `/admin/import/profiles` | Trigger FMP bulk import (unsecured, temporary) |

### DTO philosophy
- `StockDetailDto` — rich, all fields from all 3 tables, nullable quote/profile fields
- `StockSearchResultDto` — lightweight (id, ticker, name, exchange, sector) for list/search views
- Never return domain entities from endpoints

### Search priority ordering
Stocks matching the query are ordered by:
1. Ticker contains query AND ticker has no `.` (clean symbols like `AAPL`)
2. Name contains query AND ticker has no `.`
3. Ticker contains query AND ticker has `.` (exchange-qualified like `AAPL.L`)
4. Name contains query AND ticker has `.`

---

## Infrastructure / Deployment

**Cloud Run** (managed, us-central1, scale-to-zero)
**Artifact Registry**: `us-central1-docker.pkg.dev/marketpal-dev/{service}/{service}:latest`
**Docker**: always build with `--platform linux/amd64` — the team uses Mac M-series

**Cloud SQL connection from Cloud Run**: Unix socket (not TCP).
Add `--add-cloudsql-instances PROJECT:REGION:INSTANCE` to the deploy command.
Connection string format: `Host=/cloudsql/PROJECT:REGION:INSTANCE;Database=...;Username=...;Password=...`

**Local development**: connect via Cloud SQL public IP — add your IP to authorized networks in Cloud Console.
Local secrets live in `appsettings.Development.json` (gitignored).

**Deploy script**: `./deploy.sh [api|web|both]`
Requires `.env.deploy` (gitignored) — copy from `.env.deploy.example` and fill in values.

**Configuration via env vars** (Cloud Run):
ASP.NET Core maps `__` to `:` in env var names, e.g.:
- `Cors__AllowedOrigins__0` → `Cors:AllowedOrigins[0]`
- `ConnectionStrings__DefaultConnection` → `ConnectionStrings:DefaultConnection`

---

## Known Gotchas

- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` requires `<FrameworkReference Include="Microsoft.AspNetCore.App" />` in `Infrastructure.csproj` when used — without it, MSBuild breaks glob evaluation on Linux. **Do not add ASP.NET Core framework packages to Infrastructure without adding the FrameworkReference.**
- JetBrains Rider on macOS creates `bin\Debug` directories with literal backslashes. These are excluded in `.dockerignore` but will break Docker builds if they slip through.
- FMP bulk profile data has ~15,000+ rows split across multiple parts (part=0, part=1, ...). The import loops until it gets an empty response.
- `appsettings.Development.json` is gitignored — new developers need to create it manually.

---

## What Is Not Yet Built

- ASP.NET Core Identity + JWT authentication
- Financials, News, Portfolio, Watchlist domain entities and endpoints
- Scheduled import via Cloud Run Jobs (currently manual trigger)
- GitHub Actions CI/CD with Workload Identity Federation
- Local docker-compose for development
- Pagination/filtering on stock list endpoint
