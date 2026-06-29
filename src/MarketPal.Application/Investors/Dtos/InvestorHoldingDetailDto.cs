using MarketPal.Application.Common.Models;

namespace MarketPal.Application.Investors.Dtos;

public record InvestorHoldingDetailDto(
    InvestorRefDto Investor,
    StockSummaryDto Stock,
    FilerHoldingPositionDto Current,
    decimal? TotalReturnPct,
    decimal? UnrealizedGainUsd,
    IReadOnlyList<FilerHoldingTransactionDto> Transactions);
