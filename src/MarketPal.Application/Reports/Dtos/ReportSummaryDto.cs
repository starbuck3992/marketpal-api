namespace MarketPal.Application.Reports.Dtos;

/// <summary>
/// Lightweight DTO for "list reports" endpoints. Excludes the full Content payload.
/// </summary>
public record ReportSummaryDto(
    Guid Id,
    string Type,
    Guid? WatchlistId,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    DateTime CreatedAt);
