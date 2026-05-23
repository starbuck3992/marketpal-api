using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRevenueGeographicSegmentation;

public record GetRevenueGeographicSegmentationQuery(string Ticker, int FiscalYearFrom, string Period)
    : IRequest<GetRevenueGeographicSegmentationResult>;

public record GetRevenueGeographicSegmentationResult(
    bool StockFound,
    bool ValidPeriod,
    List<RevenueGeographicSegmentationDto> Data);
