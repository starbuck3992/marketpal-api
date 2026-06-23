using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorPerformance;

public record GetInvestorPerformanceQuery(string Slug) : IRequest<PerformanceDto?>;
