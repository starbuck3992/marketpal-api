using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Alerts.Commands.UpdateAlert;

public class UpdateAlertHandler(
    IAlertRepository alertRepository, IUserRepository userRepository, IAlertLimitService alertLimitService)
    : IRequestHandler<UpdateAlertCommand, UpdateAlertResult>
{
    private const int MaxNameLength = 100;

    public async Task<UpdateAlertResult> Handle(UpdateAlertCommand request, CancellationToken ct)
    {
        // Ownership — 404 (not 403) so we don't leak existence to non-owners.
        // track: true — we mutate this entity and SaveChanges below.
        var alert = await alertRepository.GetByIdForUserAsync(request.AlertId, request.UserId, track: true, ct);
        if (alert is null)
            return new UpdateAlertResult(UpdateAlertOutcome.NotFound);

        if (request.Name is not null)
        {
            var name = request.Name.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
                return new UpdateAlertResult(UpdateAlertOutcome.InvalidInput, Error: "Name must be 1-100 characters.");

            if (!string.Equals(name, alert.Name, StringComparison.Ordinal)
                && await alertRepository.ExistsByNameAsync(request.UserId, name, request.AlertId, ct))
                return new UpdateAlertResult(UpdateAlertOutcome.DuplicateName, Error: "You already have an alert with this name.");

            alert.Name = name;
        }

        if (request.IsEnabled is not null)
        {
            // Enabling a currently-disabled alert must respect the tier's enabled-alert limit.
            if (request.IsEnabled.Value && !alert.IsEnabled
                && !await alertLimitService.CanEnableMoreAsync(request.UserId, ct))
                return new UpdateAlertResult(UpdateAlertOutcome.EnabledLimitReached,
                    Error: "You've reached the number of active alerts your plan allows. Upgrade or disable another alert first.");

            alert.IsEnabled = request.IsEnabled.Value;
        }

        if (request.DeliveryChannels is not null)
        {
            if (!DeliveryChannelParser.TryNormalize(request.DeliveryChannels, out var channels, out var channelError))
                return new UpdateAlertResult(UpdateAlertOutcome.InvalidInput, Error: channelError);

            // Same all-or-nothing link check as create: don't let an edit point the alert at a channel the
            // account can't receive on.
            var links = await userRepository.GetChannelLinksAsync(request.UserId, ct) ?? new UserChannelLinks(false, false);
            if (DeliveryChannelParser.FirstUnlinkedChannel(channels, links.HasEmail, links.HasDiscord) is { } unlinked)
                return new UpdateAlertResult(UpdateAlertOutcome.ChannelNotLinked,
                    Error: DeliveryChannelParser.NotLinkedMessage(unlinked));

            alert.DeliveryChannels = channels;
        }

        // AI-summary toggle — only meaningful for report alerts; setting it on a metric alert is harmless
        // (it's ignored at delivery and nulled in the DTO).
        if (request.GenerateAiSummary is not null)
            alert.GenerateAiSummary = request.GenerateAiSummary.Value;

        alert.UpdatedAt = DateTime.UtcNow;
        await alertRepository.SaveChangesAsync(ct);

        return new UpdateAlertResult(UpdateAlertOutcome.Updated, AlertMapper.ToDto(alert));
    }
}
