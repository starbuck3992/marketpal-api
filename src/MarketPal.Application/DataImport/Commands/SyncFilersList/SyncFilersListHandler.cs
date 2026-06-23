using System.Diagnostics;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Investors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.SyncFilersList;

public class SyncFilersListHandler(
    IFmpClient fmp,
    IFilerRepository filerRepo,
    ILogger<SyncFilersListHandler> logger)
    : IRequestHandler<SyncFilersListCommand, SyncFilersListResult>
{
    private const int BatchSize = 2000;

    public async Task<SyncFilersListResult> Handle(SyncFilersListCommand request, CancellationToken ct)
    {
        logger.LogInformation("SyncFilersList started");
        var stopwatch = Stopwatch.StartNew();

        var fmpItems = await fmp.GetInstitutionalOwnershipListAsync(ct);
        if (fmpItems.Count == 0)
        {
            logger.LogWarning("SyncFilersList — FMP returned no items");
            return new SyncFilersListResult(0, 0, 0, stopwatch.ElapsedMilliseconds);
        }

        var ciks = fmpItems.Select(i => i.Cik).Distinct().ToList();
        var existingTracked = await filerRepo.GetTrackedByCiksAsync(ciks, ct);

        var now = DateTime.UtcNow;
        var updatedCount = 0;
        var newItems = new List<FmpInstitutionalOwnershipListItemData>();

        foreach (var item in fmpItems)
        {
            if (existingTracked.TryGetValue(item.Cik, out var existing))
            {
                if (existing.Name != item.Name)
                {
                    existing.Name = item.Name;
                    existing.UpdatedAt = now;
                    updatedCount++;
                }
                continue;
            }
            newItems.Add(item);
        }

        if (updatedCount > 0)
        {
            await filerRepo.SaveChangesAsync(ct);
            filerRepo.ClearChangeTracker();
        }

        var takenSlugs = new HashSet<string>(
            await filerRepo.GetAllSlugsAsync(ct),
            StringComparer.OrdinalIgnoreCase);

        var toInsert = new List<Filer>(newItems.Count);
        foreach (var item in newItems)
        {
            var baseSlug = SlugUtility.Slugify(item.Name);
            if (string.IsNullOrEmpty(baseSlug)) baseSlug = $"cik-{item.Cik}";
            if (SlugUtility.IsReserved(baseSlug)) baseSlug = $"{baseSlug}-filer";

            var slug = SlugUtility.Disambiguate(baseSlug, takenSlugs);
            takenSlugs.Add(slug);

            toInsert.Add(new Filer
            {
                Id = Guid.NewGuid(),
                Cik = item.Cik,
                Slug = slug,
                Name = item.Name,
                IsFeatured = false,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        for (var i = 0; i < toInsert.Count; i += BatchSize)
        {
            var batch = toInsert.Skip(i).Take(BatchSize).ToList();
            filerRepo.AddRange(batch);
            await filerRepo.SaveChangesAsync(ct);
            filerRepo.ClearChangeTracker();
            logger.LogDebug("SyncFilersList — inserted batch {BatchIndex}: {Count} filers", i / BatchSize, batch.Count);
        }

        stopwatch.Stop();
        logger.LogInformation(
            "SyncFilersList completed in {ElapsedMs}ms — inserted: {Inserted}, updated: {Updated}, total: {Total}",
            stopwatch.ElapsedMilliseconds, toInsert.Count, updatedCount, fmpItems.Count);

        return new SyncFilersListResult(toInsert.Count, updatedCount, fmpItems.Count, stopwatch.ElapsedMilliseconds);
    }
}
