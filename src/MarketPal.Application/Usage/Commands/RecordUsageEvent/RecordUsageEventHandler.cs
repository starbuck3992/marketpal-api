using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Usage;
using MediatR;

namespace MarketPal.Application.Usage.Commands.RecordUsageEvent;

public class RecordUsageEventHandler : IRequestHandler<RecordUsageEventCommand>
{
    private readonly IUsageEventRepository _usageEventRepository;

    public RecordUsageEventHandler(IUsageEventRepository usageEventRepository)
    {
        _usageEventRepository = usageEventRepository;
    }

    public async Task Handle(RecordUsageEventCommand request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        _usageEventRepository.Add(new UsageEvent
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            UsageType = request.UsageType,
            TargetId = request.TargetId,
            CreatedAt = now,
            UpdatedAt = now
        });

        await _usageEventRepository.SaveChangesAsync(ct);
    }
}
