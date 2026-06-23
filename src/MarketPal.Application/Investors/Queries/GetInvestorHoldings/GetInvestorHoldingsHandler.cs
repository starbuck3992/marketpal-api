using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorHoldings;

public class GetInvestorHoldingsHandler(
    InvestorSlugResolver slugResolver,
    IFilerHoldingRepository holdingRepo,
    IFilerSectorRepository sectorRepo,
    IStockRepository stockRepo)
    : IRequestHandler<GetInvestorHoldingsQuery, GetInvestorHoldingsResult>
{
    public async Task<GetInvestorHoldingsResult> Handle(GetInvestorHoldingsQuery request, CancellationToken ct)
    {
        var validQuarter = request.Quarter is >= 1 and <= 4;
        var validType = HoldingsQueryOptions.ValidTypes.Contains(request.Type);
        var validSort = HoldingsQueryOptions.ValidSorts.Contains(request.Sort);

        if (!validQuarter || !validType || !validSort)
            return new GetInvestorHoldingsResult(true, validQuarter, validType, validSort, null);

        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return new GetInvestorHoldingsResult(false, true, true, true, null);

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var skip = (page - 1) * pageSize;

        var (positions, total) = await holdingRepo.GetSnapshotAsync(
            ctx.Filer.Id, request.Year, request.Quarter, request.Type, request.Sort, skip, pageSize, ct);

        var sectors = await sectorRepo.GetByFilerAndQuarterAsync(ctx.Filer.Id, request.Year, request.Quarter, ct);

        var stockIds = positions
            .Where(p => p.StockId.HasValue)
            .Select(p => p.StockId!.Value)
            .Distinct()
            .ToList();

        var summaries = await stockRepo.GetSummariesByIdsAsync(stockIds, ct);

        var positionDtos = positions
            .Select(p => InvestorsMapper.ToHoldingDto(
                p,
                p.StockId.HasValue && summaries.TryGetValue(p.StockId.Value, out var s) ? s : null))
            .ToList();

        var sectorDtos = sectors.Select(InvestorsMapper.ToSectorDto).ToList();

        var totalSnapshotValueUsd = positionDtos.Sum(p => p.SnapshotValueUsd);
        decimal? totalCurrentValueUsd = positionDtos.Count > 0 && positionDtos.All(p => p.CurrentValueUsd.HasValue)
            ? positionDtos.Sum(p => p.CurrentValueUsd!.Value)
            : null;

        var totalPages = total > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 0;

        var snapshot = new HoldingsSnapshotDto(
            request.Year, request.Quarter, total,
            totalSnapshotValueUsd, totalCurrentValueUsd,
            positionDtos, sectorDtos, page, pageSize, totalPages);

        return new GetInvestorHoldingsResult(true, true, true, true, snapshot);
    }
}
