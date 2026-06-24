using Gridify;
using Gridify.Syntax;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Domain.Investors;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorHoldings;

public class GetInvestorHoldingsHandler(
    InvestorSlugResolver slugResolver,
    IFilerHoldingRepository holdingRepo,
    IFilerSectorRepository sectorRepo,
    IGridifyMapper<FilerHolding> gridifyMapper)
    : IRequestHandler<GetInvestorHoldingsQuery, GetInvestorHoldingsResult>
{
    public async Task<GetInvestorHoldingsResult> Handle(GetInvestorHoldingsQuery request, CancellationToken ct)
    {
        if (request.Quarter is < 1 or > 4)
            return new GetInvestorHoldingsResult(true, false, true, null, null);

        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return new GetInvestorHoldingsResult(false, true, true, null, null);

        NormalizeGridQuery(request.Grid);

        List<FilerHolding> positions;
        int total;
        try
        {
            (positions, total) = await holdingRepo.GetSnapshotAsync(
                ctx.Filer.Id, request.Year, request.Quarter, request.Grid, gridifyMapper, ct);
        }
        catch (GridifyFilteringException ex)
        {
            return new GetInvestorHoldingsResult(true, true, false, ex.Message, null);
        }
        catch (GridifyMapperException ex)
        {
            return new GetInvestorHoldingsResult(true, true, false, ex.Message, null);
        }

        var sectors = await sectorRepo.GetByFilerAndQuarterAsync(ctx.Filer.Id, request.Year, request.Quarter, ct);

        var positionDtos = positions.Select(InvestorsMapper.ToHoldingDto).ToList();
        var sectorDtos = sectors.Select(InvestorsMapper.ToSectorDto).ToList();

        var totalSnapshotValueUsd = positionDtos.Sum(p => p.SnapshotValueUsd);
        decimal? totalCurrentValueUsd = positionDtos.Count > 0 && positionDtos.All(p => p.CurrentValueUsd.HasValue)
            ? positionDtos.Sum(p => p.CurrentValueUsd!.Value)
            : null;

        var totalPages = total > 0 ? (int)Math.Ceiling(total / (double)request.Grid.PageSize) : 0;

        var snapshot = new HoldingsSnapshotDto(
            request.Year, request.Quarter, total,
            totalSnapshotValueUsd, totalCurrentValueUsd,
            positionDtos, sectorDtos, request.Grid.Page, request.Grid.PageSize, totalPages);

        return new GetInvestorHoldingsResult(true, true, true, null, snapshot);
    }

    private static void NormalizeGridQuery(GridifyQuery grid)
    {
        grid.Page = Math.Max(1, grid.Page);
        grid.PageSize = Math.Clamp(grid.PageSize == 0 ? 50 : grid.PageSize, 1, 100);
    }
}
