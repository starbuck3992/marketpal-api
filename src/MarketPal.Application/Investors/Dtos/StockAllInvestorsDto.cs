namespace MarketPal.Application.Investors.Dtos;

/// <summary>
/// ALL institutional holders of a stock for one quarter (reverse 13F view), paged,
/// largest position first. Curated investors carry <c>isTracked</c> + linking fields
/// so the FE can pin/flag them; <c>summary</c> is FMP's all-institutions aggregate
/// (the true "held by institutions" numbers).
/// </summary>
public record StockAllInvestorsDto(
    int Year,
    int Quarter,
    StockPositionsSummaryDto? Summary,
    IReadOnlyList<StockAllInvestorPositionDto> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);
