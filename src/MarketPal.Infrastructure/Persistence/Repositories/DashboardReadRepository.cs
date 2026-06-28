using System.Text;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Dashboard;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class DashboardReadRepository : RepositoryBase<DashboardRead>, IDashboardReadRepository
{
    private readonly AppDbContext _context;

    public DashboardReadRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<HashSet<Guid>> GetReadItemIdsAsync(
        Guid userId, string itemType, IEnumerable<Guid> itemIds, CancellationToken ct = default)
    {
        var ids = itemIds.ToList();
        if (ids.Count == 0) return [];

        var found = await _context.DashboardReads
            .AsNoTracking()
            .Where(r => r.UserId == userId && r.ItemType == itemType && ids.Contains(r.ItemId))
            .Select(r => r.ItemId)
            .ToListAsync(ct);

        return found.ToHashSet();
    }

    public async Task<int> MarkReadAsync(
        Guid userId, string itemType, IReadOnlyList<Guid> itemIds, CancellationToken ct = default)
    {
        if (itemIds.Count == 0) return 0;

        var now = DateTime.UtcNow;

        // EF Core has no native upsert. A parameterized INSERT ... ON CONFLICT DO NOTHING makes the mark
        // idempotent and race-safe (concurrent double-submits can't 500 on the unique index), and the
        // affected-row count is exactly the number of rows newly marked.
        var sql = new StringBuilder(
            "INSERT INTO dashboard.dashboard_reads " +
            "(\"Id\", \"UserId\", \"ItemType\", \"ItemId\", \"CreatedAt\", \"UpdatedAt\") VALUES ");
        var args = new List<object>(itemIds.Count * 6);

        for (var i = 0; i < itemIds.Count; i++)
        {
            var b = i * 6;
            if (i > 0) sql.Append(", ");
            sql.Append($"({{{b}}}, {{{b + 1}}}, {{{b + 2}}}, {{{b + 3}}}, {{{b + 4}}}, {{{b + 5}}})");
            args.Add(Guid.NewGuid());
            args.Add(userId);
            args.Add(itemType);
            args.Add(itemIds[i]);
            args.Add(now);
            args.Add(now);
        }

        sql.Append(" ON CONFLICT (\"UserId\", \"ItemType\", \"ItemId\") DO NOTHING");

        return await _context.Database.ExecuteSqlRawAsync(sql.ToString(), args, ct);
    }

    public async Task<int> RemoveReadsAsync(
        Guid userId, string itemType, IEnumerable<Guid> itemIds, CancellationToken ct = default)
    {
        var ids = itemIds.ToList();
        if (ids.Count == 0) return 0;

        return await _context.DashboardReads
            .Where(r => r.UserId == userId && r.ItemType == itemType && ids.Contains(r.ItemId))
            .ExecuteDeleteAsync(ct);
    }
}
