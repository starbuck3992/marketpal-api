using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorQuarters;

public class GetInvestorQuartersHandler(
    InvestorSlugResolver slugResolver,
    IFilerHoldingRepository holdingRepo)
    : IRequestHandler<GetInvestorQuartersQuery, List<QuarterDto>?>
{
    public async Task<List<QuarterDto>?> Handle(GetInvestorQuartersQuery request, CancellationToken ct)
    {
        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return null;

        var quarters = await holdingRepo.GetAvailableQuartersAsync(ctx.Filer.Id, ct);
        return quarters.Select(q => InvestorsMapper.ToQuarterDto(q.Year, q.Quarter)).ToList();
    }
}
