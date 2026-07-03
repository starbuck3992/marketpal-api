namespace MarketPal.Application.Dashboard.Dtos;

/// <summary>
/// One "investor just filed a 13F" dashboard highlight. Global (curated investors,
/// same for every user); only <see cref="IsRead"/> is per-user.
/// </summary>
public record DashboardFilingItemDto(
    Guid Id,
    string Slug,
    string Kind,
    string DisplayName,
    string FilerName,
    int Year,
    int Quarter,
    string Label,
    DateTime? FilingDate,
    string FormType,
    bool IsAmendment,
    bool IsRead);
