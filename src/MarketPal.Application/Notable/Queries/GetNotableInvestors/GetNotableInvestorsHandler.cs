using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetNotableInvestors;

public class GetNotableInvestorsHandler(INotableInvestorRepository notableRepo)
    : IRequestHandler<GetNotableInvestorsQuery, List<NotableInvestorListItemDto>>
{
    public async Task<List<NotableInvestorListItemDto>> Handle(
        GetNotableInvestorsQuery request, CancellationToken ct)
    {
        var investors = await notableRepo.GetActiveListWithPerformanceAsync(ct);

        return investors
            .Select(n => new NotableInvestorListItemDto(
                Id: n.Id,
                Slug: n.Slug,
                Name: n.Name,
                FundName: n.FundName,
                Style: n.Style,
                StyleLabel: n.StyleLabel,
                AvatarColor: n.AvatarColor,
                PortfolioSize: n.Performance?.PortfolioSize,
                PositionsCount: n.Performance?.PositionsCount,
                Performance1Year: n.Performance?.Performance1Year,
                LastQuarter: n.Performance?.LastQuarter
            ))
            .ToList();
    }
}
