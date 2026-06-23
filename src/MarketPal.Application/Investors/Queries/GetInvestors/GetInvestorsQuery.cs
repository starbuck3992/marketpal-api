using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestors;

public record GetInvestorsQuery(
    string Filter = "featured",
    string Sort = "aum",
    int Page = 1,
    int PageSize = 50
) : IRequest<PagedListDto<InvestorListItemDto>>;
