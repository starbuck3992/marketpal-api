using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorHoldingDetail;

public record GetInvestorHoldingDetailQuery(string Slug, string Ticker)
    : IRequest<InvestorHoldingDetailDto?>;
