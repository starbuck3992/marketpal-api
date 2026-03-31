namespace MarketPal.Application.Analysts.Dtos;

public record GradesConsensusDto(
    int StrongBuy,
    int Buy,
    int Hold,
    int Sell,
    int StrongSell,
    string Consensus);
