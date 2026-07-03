namespace MarketPal.Application.Investors.Dtos;

public record StockInvestorsDto(
    int Year,
    int Quarter,
    // "Held by tracked investors" — SUM(shares) over our curated filer set vs shares
    // outstanding, NOT the Yahoo-style all-institutions number. Null without a quote.
    decimal? PctHeldByInstitutions,
    IReadOnlyList<StockInvestorPositionDto> Investors);
