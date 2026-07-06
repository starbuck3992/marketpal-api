using MarketPal.Application.Common.Models;

namespace MarketPal.Application.Investors.Dtos;

public record InvestorHoldingDetailDto(
    InvestorRefDto Investor,
    // Null when the security isn't in our stocks table at all (foreign/delisted);
    // the accordion still renders holding + transactions, FE hides stock/price bits.
    StockSummaryDto? Stock,
    FilerHoldingPositionDto Current,
    decimal? TotalReturnPct,
    decimal? UnrealizedGainUsd,
    IReadOnlyList<FilerHoldingTransactionDto> Transactions);
