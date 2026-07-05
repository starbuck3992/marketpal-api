using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorQuarterlyPerformance;

public record GetInvestorQuarterlyPerformanceQuery(string Slug) : IRequest<GetInvestorQuarterlyPerformanceResult>;

public record GetInvestorQuarterlyPerformanceResult(
    bool InvestorFound,
    QuarterlyPerformanceDto? Data);
