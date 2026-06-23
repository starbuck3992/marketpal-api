using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Domain.Investors;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestors;

public class GetInvestorsHandler(
    IFilerRepository filerRepo,
    IPersonRepository personRepo)
    : IRequestHandler<GetInvestorsQuery, PagedListDto<InvestorListItemDto>>
{
    public async Task<PagedListDto<InvestorListItemDto>> Handle(GetInvestorsQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var skip = (page - 1) * pageSize;

        var featuredOnly = !string.Equals(request.Filter, "all", StringComparison.OrdinalIgnoreCase);
        var (filers, total) = await filerRepo.GetListAsync(featuredOnly, request.Sort, skip, pageSize, ct);

        if (filers.Count == 0)
        {
            return new PagedListDto<InvestorListItemDto>([], page, pageSize, total, 0);
        }

        var filerIds = filers.Select(f => f.Id).ToList();
        var personLookup = await personRepo.GetByPrimaryFilerIdsAsync(filerIds, ct);

        var items = filers.Select(f => MapItem(f, personLookup[f.Id].FirstOrDefault())).ToList();
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        return new PagedListDto<InvestorListItemDto>(items, page, pageSize, total, totalPages);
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
}
