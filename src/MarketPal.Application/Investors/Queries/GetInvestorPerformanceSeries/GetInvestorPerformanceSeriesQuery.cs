using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorPerformanceSeries;

public record GetInvestorPerformanceSeriesQuery(string Slug) : IRequest<GetInvestorPerformanceSeriesResult>;

public record GetInvestorPerformanceSeriesResult(
    bool InvestorFound,
    PerformanceSeriesDto? Series);
