using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetNotableInvestors;

public record GetNotableInvestorsQuery() : IRequest<List<NotableInvestorListItemDto>>;
