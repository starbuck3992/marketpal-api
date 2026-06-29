namespace MarketPal.Application.Dashboard.Dtos;

/// <summary>
/// A page of dashboard insider trades. <see cref="TotalCount"/> is the full match count (all history,
/// after any ticker filter) so the FE can compute total pages; <see cref="Items"/> is the requested
/// page slice, newest filing first.
/// </summary>
public record DashboardInsiderPageDto(
    int TotalCount,
    List<DashboardInsiderDto> Items);
