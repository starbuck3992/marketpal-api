using MediatR;

namespace MarketPal.Application.Usage.Commands.RecordUsageEvent;

public record RecordUsageEventCommand(Guid? UserId, string UsageType, Guid? TargetId) : IRequest;
