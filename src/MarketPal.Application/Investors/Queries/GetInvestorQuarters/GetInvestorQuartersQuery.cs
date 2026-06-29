using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorQuarters;

public record GetInvestorQuartersQuery(string Slug) : IRequest<List<QuarterDto>?>;
