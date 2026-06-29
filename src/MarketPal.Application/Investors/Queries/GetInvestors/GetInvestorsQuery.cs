using Gridify;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestors;

public record GetInvestorsQuery(
    bool Featured,
    GridifyQuery Grid
) : IRequest<GetInvestorsResult>;

public record GetInvestorsResult(
    bool ValidGridQuery,
    string? GridError,
    PagedListDto<InvestorListItemDto>? List);
