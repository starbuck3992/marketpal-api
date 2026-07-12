using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestor;

public class GetInvestorHandler(
    InvestorSlugResolver slugResolver,
    IFilerHoldingRepository holdingRepo)
    : IRequestHandler<GetInvestorQuery, InvestorDetailDto?>
{
    public async Task<InvestorDetailDto?> Handle(GetInvestorQuery request, CancellationToken ct)
    {
        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return null;

        var stats = await holdingRepo.GetLatestQuarterStatsAsync(ctx.Filer.Id, ct);

        QuarterDto? latestQuarter = null;
        int? holdingsCount = null;
        int? optionsCount = null;

        if (stats.HasValue)
        {
            var (year, quarter, common, options) = stats.Value;
            latestQuarter = InvestorsMapper.ToQuarterDto(year, quarter);
            holdingsCount = common;
            optionsCount = options;
        }

        var refDto = InvestorsMapper.ToRefDto(ctx.Filer, ctx.PrimaryPerson);

        return new InvestorDetailDto(
            Slug: refDto.Slug,
            Kind: refDto.Kind,
            DisplayName: refDto.DisplayName,
            FilerName: refDto.FilerName,
            Style: ctx.PrimaryPerson?.Style,
            StyleLabel: ctx.PrimaryPerson?.StyleLabel,
            Bio: ctx.PrimaryPerson?.Bio,
            BioCs: ctx.PrimaryPerson?.BioCs,
            PhotoUrl: ctx.PrimaryPerson?.PhotoUrl,
            PhotoAttribution: ctx.PrimaryPerson?.PhotoAttribution,
            AssetsUnderManagement: ctx.Filer.AssetsUnderManagement,
            LatestQuarter: latestQuarter,
            HoldingsCount: holdingsCount,
            OptionsCount: optionsCount,
            OtherPersons: ctx.OtherPersons.Select(InvestorsMapper.ToRelatedPersonDto).ToList());
    }
}
