# MarketPal – API

MarketPal was a stock research and portfolio app for retail investors. It ran at marketpal.io from 2024 to August 2026, when it closed. This is an archived copy of the backend; the frontend is in [marketpal-web](https://github.com/starbuck3992/marketpal-web).

## What it does
- REST API for portfolios, watchlists, stocks, financial statements, analysts, news, institutional investors (13F filings), insider trades, alerts and usage.
- **Portfolio import** from broker CSV exports (Trading 212, eToro and others): currency conversion, fees, and matching each row to the right listing when the same ticker trades in Europe and the US.
- **Market data import** from Financial Modeling Prep into PostgreSQL: bulk jobs for prices, statements, key metrics and filings.
- **AI analysis** with the Anthropic API: portfolio reviews, single-stock analysis, explanations of price moves and insider trades, weekly watchlist reports. Usage is metered in tokens per subscription tier.
- **Subscriptions** through Stripe (and Patreon members), with monthly token renewals.
- **Worker** service for imports, scheduled jobs and alerts (e-mail through Resend, Discord DMs).

## Architecture
.NET 10, split into layers:

```
src/MarketPal.Domain          entities and rules
src/MarketPal.Application     use cases as MediatR commands and queries, FluentValidation
src/MarketPal.Infrastructure  EF Core on PostgreSQL (Npgsql), external API clients
src/MarketPal.Api             ASP.NET Core API, JWT auth, OpenAPI (Scalar)
src/MarketPal.Worker          background jobs and alerts
tests/                        Domain, Application and integration tests
```

Also: Gridify for filtering and paging, CsvHelper for imports, Sentry for errors. Deployed on Google Cloud Run with Cloud SQL, built by Cloud Build. Secrets were supplied per environment and are not in this repository.

## Running it
```
dotnet build
dotnet test
```
Running the API needs a PostgreSQL database and keys for the data providers, Anthropic, Stripe and Resend, none of which are included. The project is closed and the repository is read-only.
