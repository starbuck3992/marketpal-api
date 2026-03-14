using MarketPal.Application.Auth.Dtos;
using MediatR;

namespace MarketPal.Application.Auth.Commands.DiscordLogin;

public record DiscordLoginCommand(string Code, string RedirectUri) : IRequest<DiscordLoginResult>;

public record DiscordLoginResult(bool Success, string? Error, AuthResultDto? User, string? Token);
