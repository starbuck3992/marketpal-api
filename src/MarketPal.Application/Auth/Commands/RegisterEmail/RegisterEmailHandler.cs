using System.Net.Mail;
using System.Text.RegularExpressions;
using MarketPal.Application.Auth.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using MediatR;

namespace MarketPal.Application.Auth.Commands.RegisterEmail;

public partial class RegisterEmailHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtService jwtService) : IRequestHandler<RegisterEmailCommand, RegisterEmailResult>
{
    public async Task<RegisterEmailResult> Handle(RegisterEmailCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var username = request.Username.Trim();
        var password = request.Password;

        if (!IsValidEmail(email))
            return new RegisterEmailResult(RegisterEmailOutcome.InvalidEmail, null, null);

        if (!UsernameRegex().IsMatch(username))
            return new RegisterEmailResult(RegisterEmailOutcome.InvalidUsername, null, null);

        if (!PasswordPolicy.IsStrong(password))
            return new RegisterEmailResult(RegisterEmailOutcome.WeakPassword, null, null);

        var existing = await userRepository.GetByEmailAsync(email, ct);
        if (existing is not null)
            return new RegisterEmailResult(RegisterEmailOutcome.EmailAlreadyUsed, null, null);

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = passwordHasher.Hash(password),
            Username = username,
            // Email-registered users are never Patreon members — the Discord guild role
            // is the only signal we trust for that flag.
            PatreonMember = false,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        userRepository.AddRange([user]);
        await userRepository.SaveChangesAsync(ct);

        var token = jwtService.GenerateToken(user.Id, user.DiscordId);
        var dto = new AuthResultDto(user.Id, user.DiscordId, user.Email, user.Username, user.GlobalName, null, user.PatreonMember, Plan: null);
        return new RegisterEmailResult(RegisterEmailOutcome.Created, dto, token);
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        return MailAddress.TryCreate(email, out _);
    }

    [GeneratedRegex(@"^[A-Za-z0-9_]{3,32}$")]
    private static partial Regex UsernameRegex();
}
