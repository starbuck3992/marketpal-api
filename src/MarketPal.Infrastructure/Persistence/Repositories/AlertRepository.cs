using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;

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

    public async Task<Alert?> GetByIdForUserAsync(Guid alertId, Guid userId, CancellationToken ct = default)
    {
        // Tracked (no AsNoTracking) — the update handler mutates this and calls SaveChanges.
        // Stock is included so handlers can return the ticker in the response DTO.
        return await _context.Alerts
            .Include(a => a.Stock)
            .SingleOrDefaultAsync(a => a.Id == alertId && a.UserId == userId, ct);
    }

    public async Task<int> CountByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.Alerts.CountAsync(a => a.UserId == userId, ct);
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
}
