using Gridify;
using Gridify.Syntax;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Domain.Investors;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestors;

public class GetInvestorsHandler(
    IFilerRepository filerRepo,
    IPersonRepository personRepo,
    IGridifyMapper<Filer> gridifyMapper)
    : IRequestHandler<GetInvestorsQuery, GetInvestorsResult>
{
    public async Task<GetInvestorsResult> Handle(GetInvestorsQuery request, CancellationToken ct)
    {
        NormalizeGridQuery(request.Grid);

        List<Filer> filers;
        int total;
        try
        {
            (filers, total) = await filerRepo.GetListAsync(request.Featured, request.Grid, gridifyMapper, ct);
        }
        catch (GridifyFilteringException ex)
        {
            return new GetInvestorsResult(false, ex.Message, null);
        }
        catch (GridifyMapperException ex)
        {
            return new GetInvestorsResult(false, ex.Message, null);
        }

        if (filers.Count == 0)
            return new GetInvestorsResult(true, null, new PagedListDto<InvestorListItemDto>([], request.Grid.Page, request.Grid.PageSize, total, 0));

        var filerIds = filers.Select(f => f.Id).ToList();
        var personLookup = await personRepo.GetByPrimaryFilerIdsAsync(filerIds, ct);

        var items = filers.Select(f => MapItem(f, personLookup[f.Id].FirstOrDefault())).ToList();
        var totalPages = total > 0 ? (int)Math.Ceiling(total / (double)request.Grid.PageSize) : 0;

        return new GetInvestorsResult(true, null, new PagedListDto<InvestorListItemDto>(items, request.Grid.Page, request.Grid.PageSize, total, totalPages));
    }

    private static InvestorListItemDto MapItem(Filer filer, Person? person)
    {
        var refDto = InvestorsMapper.ToRefDto(filer, person);

        return new InvestorListItemDto(
            Slug: refDto.Slug,
            Kind: refDto.Kind,
            DisplayName: refDto.DisplayName,
            FilerName: refDto.FilerName,
            Style: person?.Style,
            StyleLabel: person?.StyleLabel,
            AssetsUnderManagement: filer.AssetsUnderManagement,
            PositionsCount: filer.Performance?.PositionsCount,
            Performance1Year: filer.Performance?.Performance1Year,
            LastQuarter: filer.LastQuarter ?? filer.Performance?.LastQuarter);
    }

    private static void NormalizeGridQuery(GridifyQuery grid)
    {
        grid.Page = Math.Max(1, grid.Page);
        grid.PageSize = Math.Clamp(grid.PageSize == 0 ? 50 : grid.PageSize, 1, 100);
    }
}
