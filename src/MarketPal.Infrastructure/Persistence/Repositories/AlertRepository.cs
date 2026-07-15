using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class AlertRepository : RepositoryBase<Alert>, IAlertRepository
{
    private readonly AppDbContext _context;

    public AlertRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<Alert>> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.Alerts
            .AsNoTracking()
            .Include(a => a.Stock)
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<Alert?> GetByIdForUserAsync(Guid alertId, Guid userId, bool track, CancellationToken ct = default)
    {
        // Stock is included so handlers can return the ticker in the response DTO. The update handler
        // needs it tracked (track: true) to mutate + SaveChanges; read paths pass track: false.
        var query = _context.Alerts.Include(a => a.Stock);
        return await (track ? query : query.AsNoTracking())
            .SingleOrDefaultAsync(a => a.Id == alertId && a.UserId == userId, ct);
    }

    public async Task<bool> TryInsertAsync(Alert alert, CancellationToken ct = default)
    {
        _context.Alerts.Add(alert);
        try
        {
            await _context.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Concurrent create race: another request inserted a row that collides on the (UserId, Name)
            // index or one of the partial rule indexes between our pre-check and this write. The unique
            // index preserves integrity (no duplicate row); drop the rejected tracked insert so the caller
            // can re-check and return the right 409 outcome.
            _context.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<int> CountByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.Alerts.CountAsync(a => a.UserId == userId, ct);
    }

    public async Task<int> CountEnabledByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.Alerts.CountAsync(a => a.UserId == userId && a.IsEnabled, ct);
    }

    public async Task<int> DisableEnabledExceptNewestAsync(Guid userId, int keep, CancellationToken ct = default)
    {
        if (keep <= 0)
            return await _context.Alerts
                .Where(a => a.UserId == userId && a.IsEnabled)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(a => a.IsEnabled, false)
                    .SetProperty(a => a.UpdatedAt, _ => DateTime.UtcNow), ct);

        // The newest `keep` enabled alerts stay on; everything else enabled is disabled.
        var keepIds = await _context.Alerts
            .AsNoTracking()
            .Where(a => a.UserId == userId && a.IsEnabled)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => a.Id)
            .Take(keep)
            .ToListAsync(ct);

        return await _context.Alerts
            .Where(a => a.UserId == userId && a.IsEnabled && !keepIds.Contains(a.Id))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.IsEnabled, false)
                .SetProperty(a => a.UpdatedAt, _ => DateTime.UtcNow), ct);
    }

    public async Task<bool> ExistsByNameAsync(
        Guid userId, string name, Guid? excludeAlertId = null, CancellationToken ct = default)
    {
        var query = _context.Alerts.Where(a => a.UserId == userId && a.Name == name);

        if (excludeAlertId.HasValue)
            query = query.Where(a => a.Id != excludeAlertId.Value);

        return await query.AnyAsync(ct);
    }

    public async Task<bool> MetricAlertExistsAsync(
        Guid userId, Guid stockId, string metricName, AlertOperator op, decimal threshold, AlertFrequency frequency,
        CancellationToken ct = default)
    {
        return await _context.Alerts.AnyAsync(a =>
            a.UserId == userId
            && a.StockId == stockId
            && a.Type == AlertType.MetricThreshold
            && a.MetricName == metricName
            && a.Operator == op
            && a.ThresholdValue == threshold
            && a.Frequency == frequency, ct);
    }

    public async Task<bool> ReportAlertExistsAsync(
        Guid userId, Guid stockId, ReportEventType eventType, CancellationToken ct = default)
    {
        return await _context.Alerts.AnyAsync(a =>
            a.UserId == userId
            && a.StockId == stockId
            && a.Type == AlertType.ReportEvent
            && a.EventType == eventType, ct);
    }

    public async Task<int> DeleteForUserAsync(Guid alertId, Guid userId, CancellationToken ct = default)
    {
        return await _context.Alerts
            .Where(a => a.Id == alertId && a.UserId == userId)
            .ExecuteDeleteAsync(ct);
    }

    public async Task<int> DisableAllForUserAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.Alerts
            .Where(a => a.UserId == userId && a.IsEnabled)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.IsEnabled, false)
                .SetProperty(a => a.UpdatedAt, _ => DateTime.UtcNow), ct);
    }

    public async Task<List<Guid>> GetStockIdsWithEnabledAlertsAsync(AlertType type, CancellationToken ct = default)
    {
        return await _context.Alerts
            .AsNoTracking()
            .Where(a => a.IsEnabled && a.Type == type)
            .Select(a => a.StockId)
            .Distinct()
            .ToListAsync(ct);
    }

    public async Task<List<Guid>> GetStockIdsWithEnabledReportAlertsAsync(ReportEventType eventType, CancellationToken ct = default)
    {
        return await _context.Alerts
            .AsNoTracking()
            .Where(a => a.IsEnabled && a.Type == AlertType.ReportEvent && a.EventType == eventType)
            .Select(a => a.StockId)
            .Distinct()
            .ToListAsync(ct);
    }

    public async Task<List<Alert>> GetEnabledByStockAndTypeAsync(Guid stockId, AlertType type, CancellationToken ct = default)
    {
        return await _context.Alerts
            .AsNoTracking()
            .Where(a => a.StockId == stockId && a.IsEnabled && a.Type == type)
            .ToListAsync(ct);
    }

    public async Task<List<Guid>> GetStockIdsWithEnabledMetricInAsync(
        IReadOnlyCollection<string> metricNames, CancellationToken ct = default)
    {
        if (metricNames.Count == 0) return [];

        return await _context.Alerts
            .AsNoTracking()
            .Where(a => a.IsEnabled
                        && a.Type == AlertType.MetricThreshold
                        && a.MetricName != null
                        && metricNames.Contains(a.MetricName))
            .Select(a => a.StockId)
            .Distinct()
            .ToListAsync(ct);
    }
}
