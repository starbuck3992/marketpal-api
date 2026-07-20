using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using MediatR;

namespace MarketPal.Application.Alerts.Commands.CreateReportAlert;

public class CreateReportAlertHandler(
    IStockRepository stockRepository,
    IAlertRepository alertRepository,
    IUserRepository userRepository,
    IAlertLimitService alertLimitService)
    : IRequestHandler<CreateReportAlertCommand, CreateReportAlertResult>
{
    private const int MaxNameLength = 100;

    public async Task<CreateReportAlertResult> Handle(CreateReportAlertCommand request, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            return Invalid("Name is required and must be 1-100 characters.");

        if (!Enum.TryParse<ReportEventType>(request.EventType?.Trim(), ignoreCase: true, out var eventType) || !Enum.IsDefined(eventType))
            return Invalid("Event type must be one of: Earnings, Insider.");

        if (!DeliveryChannelParser.TryNormalize(request.DeliveryChannels, out var channels, out var channelError))
            return Invalid(channelError!);

        // Reject any channel the account can't actually receive on (e.g. Discord chosen but no Discord linked),
        // all-or-nothing — otherwise the fire would be raised and then fail permanently at delivery.
        var links = await userRepository.GetChannelLinksAsync(request.UserId, ct) ?? new UserChannelLinks(false, false);
        if (DeliveryChannelParser.FirstUnlinkedChannel(channels, links.HasEmail, links.HasDiscord) is { } unlinked)
            return new CreateReportAlertResult(CreateReportAlertOutcome.ChannelNotLinked,
                Error: DeliveryChannelParser.NotLinkedMessage(unlinked));

        var ticker = request.Ticker?.Trim().ToUpper() ?? string.Empty;
        var tickerToId = await stockRepository.GetTickerIdMapAsync([ticker], ct);
        if (!tickerToId.TryGetValue(ticker, out var stockId))
            return Invalid($"Unknown ticker '{request.Ticker}'.");

        // Best-effort per-user cap: under a rare concurrent-create race two requests can both pass this
        // read and overshoot by a row or two. A soft limit doesn't warrant a serializable transaction here.
        if (await alertRepository.CountByUserIdAsync(request.UserId, ct) >= alertLimitService.TotalAlertCap)
            return new CreateReportAlertResult(CreateReportAlertOutcome.LimitReached,
                Error: $"You have reached the maximum of {alertLimitService.TotalAlertCap} alerts.");

        if (await alertRepository.ExistsByNameAsync(request.UserId, name, null, ct))
            return new CreateReportAlertResult(CreateReportAlertOutcome.DuplicateName,
                Error: "You already have an alert with this name.");

        if (await alertRepository.ReportAlertExistsAsync(request.UserId, stockId, eventType, ct))
            return new CreateReportAlertResult(CreateReportAlertOutcome.DuplicateRule,
                Error: "You already have this report alert.");

        // Enabled only if the user's tier has room; otherwise created DISABLED (config saved, ready to
        // enable after they upgrade / free a slot). No-sub users (limit 0) always land disabled.
        var canEnable = await alertLimitService.CanEnableMoreAsync(request.UserId, ct);

        var now = DateTime.UtcNow;
        var alert = new Alert
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            StockId = stockId,
            Type = AlertType.ReportEvent,
            Name = name,
            IsEnabled = canEnable,
            DeliveryChannels = channels,
            EventType = eventType,
            GenerateAiSummary = request.GenerateAiSummary,
            CreatedAt = now,
            UpdatedAt = now
        };

        // The pre-checks above are the fast path; the unique indexes are the concurrency backstop.
        // If a racing create won between the checks and here, re-check to return the right 409 (not a 500).
        if (!await alertRepository.TryInsertAsync(alert, ct))
        {
            return await alertRepository.ExistsByNameAsync(request.UserId, name, null, ct)
                ? new CreateReportAlertResult(CreateReportAlertOutcome.DuplicateName,
                    Error: "You already have an alert with this name.")
                : new CreateReportAlertResult(CreateReportAlertOutcome.DuplicateRule,
                    Error: "You already have this report alert.");
        }

        return new CreateReportAlertResult(CreateReportAlertOutcome.Created, alert.Id, CreatedDisabled: !canEnable);

        static CreateReportAlertResult Invalid(string error) =>
            new(CreateReportAlertOutcome.InvalidInput, Error: error);
    }
}
