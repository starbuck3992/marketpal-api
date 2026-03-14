using MarketPal.Application.Auth.Dtos;
using MediatR;

namespace MarketPal.Application.Auth.Queries.GetCurrentUser;

public record GetCurrentUserQuery(Guid UserId) : IRequest<CurrentUserDto?>;
