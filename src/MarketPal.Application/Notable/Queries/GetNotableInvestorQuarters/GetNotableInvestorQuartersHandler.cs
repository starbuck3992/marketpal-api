using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetNotableInvestorQuarters;

public class GetNotableInvestorQuartersHandler(
    INotableInvestorRepository notableRepo,
    IInvestorPortfolioRepository portfolioRepo)
    : IRequestHandler<GetNotableInvestorQuartersQuery, GetNotableInvestorQuartersResult>
{
    public async Task<GetNotableInvestorQuartersResult> Handle(
        GetNotableInvestorQuartersQuery request, CancellationToken ct)
    {
        var investor = await notableRepo.GetBySlugWithPerformanceAsync(request.Slug, ct);
        if (investor is null)
        {
            return new GetNotableInvestorQuartersResult(InvestorFound: false, Quarters: []);
        }

        var quarters = await portfolioRepo.GetAvailableQuartersAsync(investor.Id, ct);
        var dtos = quarters.Select(q => new QuarterDto(q.Year, q.Quarter)).ToList();

        return new GetNotableInvestorQuartersResult(InvestorFound: true, Quarters: dtos);
    }
}
