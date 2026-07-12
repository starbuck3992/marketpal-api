using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Dashboard.Dtos;
using MarketPal.Application.Investors;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardFilingsHighlights;

public class GetDashboardFilingsHighlightsHandler(
    IFilerFilingRepository filingRepo,
    IPersonRepository personRepo,
    IDashboardReadRepository dashboardReadRepository)
    : IRequestHandler<GetDashboardFilingsHighlightsQuery, List<DashboardFilingItemDto>>
{
    private const int MaxLimit = 50;

    public async Task<List<DashboardFilingItemDto>> Handle(
        GetDashboardFilingsHighlightsQuery request, CancellationToken ct)
    {
        var limit = Math.Clamp(request.Limit, 1, MaxLimit);

        var filings = await filingRepo.GetRecentAsync(limit, ct);
        if (filings.Count == 0) return [];

        var filerIds = filings.Select(f => f.FilerId).Distinct().ToList();
        var personLookup = await personRepo.GetByPrimaryFilerIdsAsync(filerIds, ct);
        var read = await dashboardReadRepository.GetReadItemIdsAsync(
            request.UserId, DashboardItemTypes.Filing, filings.Select(f => f.Id), ct);

        return filings.Select(f =>
        {
            var person = personLookup[f.FilerId].FirstOrDefault();
            var refDto = InvestorsMapper.ToRefDto(f.Filer!, person);
            return new DashboardFilingItemDto(
                Id: f.Id,
                Slug: refDto.Slug,
                Kind: refDto.Kind,
                DisplayName: refDto.DisplayName,
                FilerName: refDto.FilerName,
                Year: f.Year,
                Quarter: f.Quarter,
                Label: InvestorsMapper.FormatQuarterLabel(f.Year, f.Quarter),
                FilingDate: f.FilingDate,
                FormType: f.FormType,
                IsAmendment: f.FormType.EndsWith("/A", StringComparison.Ordinal),
                IsRead: read.Contains(f.Id));
        }).ToList();
    }
}
