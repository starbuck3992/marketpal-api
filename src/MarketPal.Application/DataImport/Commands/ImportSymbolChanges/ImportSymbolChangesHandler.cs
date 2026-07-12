using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportSymbolChanges;

public class ImportSymbolChangesHandler(
    IFmpClient fmp,
    ISymbolChangeRepository repo,
    ILogger<ImportSymbolChangesHandler> logger)
    : IRequestHandler<ImportSymbolChangesCommand, ImportSymbolChangesResult>
{
    public async Task<ImportSymbolChangesResult> Handle(ImportSymbolChangesCommand request, CancellationToken ct)
    {
        var items = await fmp.GetSymbolChangeListAsync(request.Limit, ct);
        if (items.Count == 0)
        {
            logger.LogWarning("ImportSymbolChanges: FMP returned no rename entries");
            return new ImportSymbolChangesResult(0, 0);
        }

        var existing = await repo.GetExistingPairsAsync(ct);
        var now = DateTime.UtcNow;

        var toAdd = items
            .Where(i => existing.Add((i.OldSymbol, i.NewSymbol))) // Add returns false if already present → dedup within-batch too
            .Select(i => new SymbolChange
            {
                Id = Guid.NewGuid(),
                Date = i.Date == default ? null : i.Date,
                OldSymbol = i.OldSymbol,
                NewSymbol = i.NewSymbol,
                Name = string.IsNullOrWhiteSpace(i.Name) ? null : i.Name,
                CreatedAt = now,
                UpdatedAt = now,
            })
            .ToList();

        if (toAdd.Count > 0)
        {
            repo.AddRange(toAdd);
            await repo.SaveChangesAsync(ct);
        }

        logger.LogInformation("ImportSymbolChanges: {Fetched} fetched, {Inserted} new", items.Count, toAdd.Count);
        return new ImportSymbolChangesResult(items.Count, toAdd.Count);
    }
}
