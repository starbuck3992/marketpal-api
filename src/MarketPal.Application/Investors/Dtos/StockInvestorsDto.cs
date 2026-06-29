namespace MarketPal.Application.Investors.Dtos;

public record StockInvestorsDto(
    int Year,
    int Quarter,
    IReadOnlyList<StockInvestorPositionDto> Investors);
