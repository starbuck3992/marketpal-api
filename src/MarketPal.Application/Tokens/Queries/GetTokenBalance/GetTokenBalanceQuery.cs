using MarketPal.Application.Tokens.Dtos;
using MediatR;

namespace MarketPal.Application.Tokens.Queries.GetTokenBalance;

public record GetTokenBalanceQuery(Guid UserId) : IRequest<TokenBalanceDto?>;
