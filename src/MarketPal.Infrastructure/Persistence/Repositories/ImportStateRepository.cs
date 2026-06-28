using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class ImportStateRepository : RepositoryBase<StockImportState>, IImportStateRepository
{
    private readonly AppDbContext _context;

    public ImportStateRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<DateTime?> GetLastImportedAtAsync(Guid stockId, string dataType, CancellationToken ct = default)
    {
        return await _context.StockImportStates
            .AsNoTracking()
            .Where(s => s.StockId == stockId && s.DataType == dataType)
            .Select(s => (DateTime?)s.LastImportedAt)
            .SingleOrDefaultAsync(ct);
    }

    public async Task MarkImportedAsync(Guid stockId, string dataType, DateTime importedAt, CancellationToken ct = default)
    {
        var existing = await _context.StockImportStates
            .SingleOrDefaultAsync(s => s.StockId == stockId && s.DataType == dataType, ct);

        var now = DateTime.UtcNow;
        if (existing is null)
        {
            _context.StockImportStates.Add(new StockImportState
            {
                Id = Guid.NewGuid(),
                StockId = stockId,
                DataType = dataType,
                LastImportedAt = importedAt,
                CreatedAt = now,
                UpdatedAt = now
            });
        }
        else
        {
            existing.LastImportedAt = importedAt;
            existing.UpdatedAt = now;
        }

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Concurrent first-import race: another request inserted the (StockId, DataType) row
            // between our read and write (the unique index rejects the duplicate). The marker is set
            // either way — freshness metadata is best-effort — so drop the conflicting tracked insert.
            _context.ChangeTracker.Clear();
        }
    }
}
