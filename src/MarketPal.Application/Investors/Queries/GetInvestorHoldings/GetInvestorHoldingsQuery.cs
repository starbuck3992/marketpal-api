using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorHoldings;

public record GetInvestorHoldingsQuery(
    string Slug,
    int Year,
    int Quarter,
    string Type = "common",
    string Sort = "biggest-holdings",
    int Page = 1,
    int PageSize = 50
) : IRequest<GetInvestorHoldingsResult>;

public static class HoldingsQueryOptions
{
    public static readonly IReadOnlySet<string> ValidTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "common", "options", "all"
    };

    public static readonly IReadOnlySet<string> ValidSorts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "biggest-holdings", "latest-trades", "new"
    };
}

public record GetInvestorHoldingsResult(
    bool InvestorFound,
    bool ValidQuarter,
    bool ValidType,
    bool ValidSort,
    HoldingsSnapshotDto? Snapshot);
