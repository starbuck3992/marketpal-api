using MarketPal.Application.Auth.Dtos;
using MediatR;

namespace MarketPal.Application.Auth.Commands.EmailLogin;

public record EmailLoginCommand(string Email, string Password)
    : IRequest<EmailLoginResult>;

public enum EmailLoginOutcome
{
    Success,
    InvalidCredentials
}

public record EmailLoginResult(EmailLoginOutcome Outcome, AuthResultDto? User, string? Token);
