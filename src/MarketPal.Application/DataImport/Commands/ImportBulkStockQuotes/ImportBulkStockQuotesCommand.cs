using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkStockQuotes;

/// <summary>MaxParts caps how many bulk parts are fetched (one FMP call each) — for cheap smoke tests on rate-limited keys. Null = all parts.</summary>
public record ImportBulkStockQuotesCommand(int? MaxParts = null) : IRequest;
