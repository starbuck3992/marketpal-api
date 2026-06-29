using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestor;

public record GetInvestorQuery(string Slug) : IRequest<InvestorDetailDto?>;
