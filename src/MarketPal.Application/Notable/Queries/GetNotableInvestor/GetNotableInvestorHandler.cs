using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetNotableInvestor;

public class GetNotableInvestorHandler(
    INotableInvestorRepository notableRepo,
    IInvestorPortfolioRepository portfolioRepo,
    IInvestorSectorRepository sectorRepo)
    : IRequestHandler<GetNotableInvestorQuery, GetNotableInvestorResult>
{
    private const int SnapshotPreviewSize = 20;

    public async Task<GetNotableInvestorResult> Handle(
        GetNotableInvestorQuery request, CancellationToken ct)
    {
        var investor = await notableRepo.GetBySlugWithPerformanceAsync(request.Slug, ct);
        if (investor is null) return new GetNotableInvestorResult(InvestorFound: false, Detail: null);

        var latestQuarter = await portfolioRepo.GetLatestQuarterForInvestorAsync(investor.Id, ct);
        PortfolioSnapshotDto? snapshot = null;

        if (latestQuarter is not null)
        {
            var (year, quarter) = latestQuarter.Value;
            var (positions, totalPositions) = await portfolioRepo.GetSnapshotAsync(
                investor.Id, year, quarter, skip: 0, take: SnapshotPreviewSize, ct);
            var sectors = await sectorRepo.GetSnapshotAsync(investor.Id, year, quarter, ct);

            snapshot = new PortfolioSnapshotDto(
                Year: year,
                Quarter: quarter,
                TotalPositions: totalPositions,
                Positions: positions.Select(NotableMapper.ToPositionDto).ToList(),
                Sectors: sectors.Select(NotableMapper.ToSectorDto).ToList()
            );
        }

        var detail = new NotableInvestorDetailDto(
            Id: investor.Id,
            Slug: investor.Slug,
            Name: investor.Name,
            FundName: investor.FundName,
            Style: investor.Style,
            StyleLabel: investor.StyleLabel,
            Bio: investor.Bio,
            BioCs: investor.BioCs,
            AvatarColor: investor.AvatarColor,
            Performance: investor.Performance is null ? null : NotableMapper.ToPerformanceDto(investor.Performance),
            LatestSnapshot: snapshot
        );

        return new GetNotableInvestorResult(InvestorFound: true, Detail: detail);
    }
}
