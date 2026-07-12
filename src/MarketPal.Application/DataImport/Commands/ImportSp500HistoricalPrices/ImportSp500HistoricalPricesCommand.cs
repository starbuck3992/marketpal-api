using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportSp500HistoricalPrices;

/// <summary>
/// Daily ingest of ^SP500TR end-of-day prices into market.historical_prices. High-water-mark:
/// fetches from the latest stored date (or ~10 years back on first run) to today, then upserts —
/// self-backfilling on first run and self-healing any gap since the last run.
/// </summary>
public record ImportSp500HistoricalPricesCommand : IRequest<ImportSp500HistoricalPricesResult>;

/// <summary>How many EOD points FMP returned and how many were newly inserted this run.</summary>
public record ImportSp500HistoricalPricesResult(int Fetched, int Inserted);
