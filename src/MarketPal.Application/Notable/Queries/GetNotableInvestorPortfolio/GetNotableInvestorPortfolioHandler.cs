using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetNotableInvestorPortfolio;

public class GetNotableInvestorPortfolioHandler(
    INotableInvestorRepository notableRepo,
    IInvestorPortfolioRepository portfolioRepo,
    IInvestorSectorRepository sectorRepo)
    : IRequestHandler<GetNotableInvestorPortfolioQuery, GetNotableInvestorPortfolioResult>
{
    public async Task<GetNotableInvestorPortfolioResult> Handle(
        GetNotableInvestorPortfolioQuery request, CancellationToken ct)
    {
        if (request.Quarter is < 1 or > 4)
        {
            return new GetNotableInvestorPortfolioResult(
                GetNotableInvestorPortfolioOutcome.InvalidQuarter, null);
        }

        var investor = await notableRepo.GetBySlugWithPerformanceAsync(request.Slug, ct);
        if (investor is null)
        {
            return new GetNotableInvestorPortfolioResult(
                GetNotableInvestorPortfolioOutcome.NotFound, null);
        }

        var positions = await portfolioRepo.GetSnapshotAsync(investor.Id, request.Year, request.Quarter, ct);
        var sectors = await sectorRepo.GetSnapshotAsync(investor.Id, request.Year, request.Quarter, ct);

        if (positions.Count == 0 && sectors.Count == 0)
        {
            return new GetNotableInvestorPortfolioResult(
                GetNotableInvestorPortfolioOutcome.NotFound, null);
        }

        var snapshot = new PortfolioSnapshotDto(
            Year: request.Year,
            Quarter: request.Quarter,
            Positions: positions.Select(NotableMapper.ToPositionDto).ToList(),
            Sectors: sectors.Select(NotableMapper.ToSectorDto).ToList()
        );

        return new GetNotableInvestorPortfolioResult(
            GetNotableInvestorPortfolioOutcome.Returned, snapshot);
    }
}
