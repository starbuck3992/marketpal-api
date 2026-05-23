using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRevenueProductSegmentation;

public record GetRevenueProductSegmentationQuery(string Ticker, int FiscalYearFrom, string Period)
    : IRequest<GetRevenueProductSegmentationResult>;

public record GetRevenueProductSegmentationResult(
    bool StockFound,
    bool ValidPeriod,
    List<RevenueProductSegmentationDto> Data);
