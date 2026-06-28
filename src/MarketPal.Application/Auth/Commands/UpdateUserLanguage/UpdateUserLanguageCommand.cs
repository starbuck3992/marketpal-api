using MediatR;

namespace MarketPal.Application.Auth.Commands.UpdateUserLanguage;

public record UpdateUserLanguageCommand(Guid UserId, string Language)
    : IRequest<UpdateUserLanguageResult>;

public enum UpdateUserLanguageOutcome { Updated, InvalidLanguage, UserNotFound }

public record UpdateUserLanguageResult(UpdateUserLanguageOutcome Outcome);
