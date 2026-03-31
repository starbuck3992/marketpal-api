namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpGradesConsensusData(
    int StrongBuy,
    int Buy,
    int Hold,
    int Sell,
    int StrongSell,
    string Consensus);
