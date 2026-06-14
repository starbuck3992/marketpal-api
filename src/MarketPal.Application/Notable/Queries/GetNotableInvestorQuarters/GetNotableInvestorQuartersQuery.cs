using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetNotableInvestorQuarters;

public record GetNotableInvestorQuartersQuery(string Slug) : IRequest<GetNotableInvestorQuartersResult>;

public record GetNotableInvestorQuartersResult(
    bool InvestorFound,
    List<QuarterDto> Quarters
);
