using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorsPerformanceStats;

public record GetInvestorsPerformanceStatsQuery : IRequest<PerformanceStatsDto>;
