namespace MarketPal.Application.Notable.Dtos;

public record StockNotableInvestorsDto(
    int Year,
    int Quarter,
    List<StockNotableInvestorPositionDto> Investors
);
