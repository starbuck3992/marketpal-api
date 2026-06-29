using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Ai;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class AiSummaryRepository : RepositoryBase<AiSummary>, IAiSummaryRepository
{
    private readonly AppDbContext _context;

    public AiSummaryRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<AiSummary?> FindAsync(string summaryType, string targetKey, CancellationToken ct = default)
    {
        return await _context.AiSummaries
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.SummaryType == summaryType && s.TargetKey == targetKey, ct);
    }

    public async Task<bool> IsUnlockedAsync(Guid userId, Guid aiSummaryId, CancellationToken ct = default)
    {
        return await _context.AiSummaryUnlocks
            .AsNoTracking()
            .AnyAsync(u => u.UserId == userId && u.AiSummaryId == aiSummaryId, ct);
    }

    public async Task<HashSet<string>> GetExistingTargetKeysAsync(
        string summaryType, IEnumerable<string> targetKeys, CancellationToken ct = default)
    {
        var keys = targetKeys.ToList();
        var found = await _context.AiSummaries
            .AsNoTracking()
            .Where(s => s.SummaryType == summaryType && keys.Contains(s.TargetKey))
            .Select(s => s.TargetKey)
            .ToListAsync(ct);

        return found.ToHashSet();
    }

    public async Task<HashSet<string>> GetUnlockedTargetKeysAsync(
        Guid userId, string summaryType, IEnumerable<string> targetKeys, CancellationToken ct = default)
    {
        var keys = targetKeys.ToList();
        var found = await _context.AiSummaryUnlocks
            .AsNoTracking()
            .Where(u => u.UserId == userId
                        && u.AiSummary.SummaryType == summaryType
                        && keys.Contains(u.AiSummary.TargetKey))
            .Select(u => u.AiSummary.TargetKey)
            .ToListAsync(ct);

        return found.ToHashSet();
    }

    public void AddSummary(AiSummary summary)
    {
        _context.AiSummaries.Add(summary);
    }

    public void AddUnlock(AiSummaryUnlock unlock)
    {
        _context.AiSummaryUnlocks.Add(unlock);
    }

    public async Task SetContentCsAsync(Guid aiSummaryId, string contentCs, CancellationToken ct = default)
    {
        await _context.AiSummaries
            .Where(s => s.Id == aiSummaryId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.ContentCs, contentCs)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), ct);
    }
}
