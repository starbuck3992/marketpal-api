namespace MarketPal.Application.Portfolio.Dtos;

/// <summary>
/// A page of portfolio earnings. <see cref="TotalCount"/> is the full match count (all history up to
/// the +14d lookahead, after any ticker filter) so the FE can compute total pages; <see cref="Items"/>
/// is the requested page slice, newest first.
/// </summary>
public record PortfolioEarningsPageDto(
    int TotalCount,
    List<PortfolioEarningsDto> Items);
