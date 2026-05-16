using MarketPal.Application.Auth.Dtos;
using MediatR;

namespace MarketPal.Application.Auth.Commands.RegisterEmail;

public record RegisterEmailCommand(string Email, string Password, string Username)
    : IRequest<RegisterEmailResult>;

public enum RegisterEmailOutcome
{
    Created,
    InvalidEmail,
    WeakPassword,
    InvalidUsername,
    EmailAlreadyUsed
}

public record RegisterEmailResult(RegisterEmailOutcome Outcome, AuthResultDto? User, string? Token);
