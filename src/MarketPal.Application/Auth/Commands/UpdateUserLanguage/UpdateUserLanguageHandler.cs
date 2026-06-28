using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using MediatR;

namespace MarketPal.Application.Auth.Commands.UpdateUserLanguage;

public class UpdateUserLanguageHandler(IUserRepository userRepository)
    : IRequestHandler<UpdateUserLanguageCommand, UpdateUserLanguageResult>
{
    public async Task<UpdateUserLanguageResult> Handle(
        UpdateUserLanguageCommand request, CancellationToken ct)
    {
        // Locale codes are stored lowercase; normalize so "CS"/"En" still validate and persist cleanly.
        var language = request.Language?.Trim().ToLowerInvariant() ?? string.Empty;

        if (!UserLanguages.IsSupported(language))
            return new UpdateUserLanguageResult(UpdateUserLanguageOutcome.InvalidLanguage);

        var updated = await userRepository.SetLanguageAsync(request.UserId, language, ct);
        return new UpdateUserLanguageResult(
            updated ? UpdateUserLanguageOutcome.Updated : UpdateUserLanguageOutcome.UserNotFound);
    }
}
