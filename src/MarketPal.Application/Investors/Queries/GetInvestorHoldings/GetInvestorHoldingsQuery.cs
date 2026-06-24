using Gridify;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorHoldings;

public record GetInvestorHoldingsQuery(
    string Slug,
    int Year,
    int Quarter,
    GridifyQuery Grid
) : IRequest<GetInvestorHoldingsResult>;

public record GetInvestorHoldingsResult(
    bool InvestorFound,
    bool ValidQuarter,
    bool ValidGridQuery,
    string? GridError,
    HoldingsSnapshotDto? Snapshot);
