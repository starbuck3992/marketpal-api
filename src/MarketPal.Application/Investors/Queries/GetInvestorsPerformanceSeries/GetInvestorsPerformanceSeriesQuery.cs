using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorsPerformanceSeries;

/// <summary>Aggregate "our investors vs S&amp;P 500" series, equal-weighted across featured filers.</summary>
public record GetInvestorsPerformanceSeriesQuery : IRequest<PerformanceSeriesDto>;
