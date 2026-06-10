using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetNotableInvestor;

public record GetNotableInvestorQuery(string Slug) : IRequest<GetNotableInvestorResult>;

public record GetNotableInvestorResult(
    bool InvestorFound,
    NotableInvestorDetailDto? Detail
);
