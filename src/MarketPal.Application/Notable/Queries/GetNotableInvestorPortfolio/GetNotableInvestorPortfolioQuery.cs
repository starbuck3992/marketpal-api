using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetNotableInvestorPortfolio;

public record GetNotableInvestorPortfolioQuery(string Slug, int Year, int Quarter)
    : IRequest<GetNotableInvestorPortfolioResult>;

public enum GetNotableInvestorPortfolioOutcome
{
    Returned,
    InvalidQuarter,
    NotFound
}

public record GetNotableInvestorPortfolioResult(
    GetNotableInvestorPortfolioOutcome Outcome,
    PortfolioSnapshotDto? Snapshot
);
