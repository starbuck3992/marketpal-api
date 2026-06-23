using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorPerformance;

public class GetInvestorPerformanceHandler(
    InvestorSlugResolver slugResolver,
    IFilerPerformanceRepository performanceRepo)
    : IRequestHandler<GetInvestorPerformanceQuery, PerformanceDto?>
{
    public async Task<PerformanceDto?> Handle(GetInvestorPerformanceQuery request, CancellationToken ct)
    {
        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return null;

        var perf = await performanceRepo.GetByFilerIdAsync(ctx.Filer.Id, ct);
        return InvestorsMapper.ToPerformanceDto(perf);
    }
}
