using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using MediatR;

namespace MarketPal.Application.Alerts.Commands.CreateMetricAlert;

public class CreateMetricAlertHandler(
    IStockRepository stockRepository,
    IAlertRepository alertRepository,
    IUserRepository userRepository,
    IAlertLimitService alertLimitService)
    : IRequestHandler<CreateMetricAlertCommand, CreateMetricAlertResult>
{
    private const int MaxNameLength = 100;

    public async Task<CreateMetricAlertResult> Handle(CreateMetricAlertCommand request, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            return Invalid("Name is required and must be 1-100 characters.");

        if (!Enum.TryParse<AlertOperator>(request.Operator?.Trim(), ignoreCase: true, out var op) || !Enum.IsDefined(op))
            return Invalid("Operator must be one of: GreaterThan, LessThan, GreaterThanOrEqual, LessThanOrEqual, EqualTo.");

        if (!Enum.TryParse<AlertFrequency>(request.Frequency?.Trim(), ignoreCase: true, out var frequency) || !Enum.IsDefined(frequency))
            return Invalid("Frequency must be one of: Annual, Quarterly.");

        var metricName = AlertMetricCatalog.Canonicalize(request.MetricName);
        if (metricName is null)
            return Invalid($"Unknown metric '{request.MetricName}'. See GET /alerts/metrics for the allowed set.");

        if (!DeliveryChannelParser.TryNormalize(request.DeliveryChannels, out var channels, out var channelError))
            return Invalid(channelError!);

        // Reject any channel the account can't actually receive on (e.g. Email chosen but no email linked),
        // all-or-nothing — otherwise the fire would be raised and then fail permanently at delivery.
        var links = await userRepository.GetChannelLinksAsync(request.UserId, ct) ?? new UserChannelLinks(false, false);
        if (DeliveryChannelParser.FirstUnlinkedChannel(channels, links.HasEmail, links.HasDiscord) is { } unlinked)
            return new CreateMetricAlertResult(CreateMetricAlertOutcome.ChannelNotLinked,
                Error: DeliveryChannelParser.NotLinkedMessage(unlinked));

        var ticker = request.Ticker?.Trim().ToUpper() ?? string.Empty;
        var tickerToId = await stockRepository.GetTickerIdMapAsync([ticker], ct);
        if (!tickerToId.TryGetValue(ticker, out var stockId))
            return Invalid($"Unknown ticker '{request.Ticker}'.");

        // Best-effort per-user cap: under a rare concurrent-create race two requests can both pass this
        // read and overshoot by a row or two. A soft limit doesn't warrant a serializable transaction here.
        if (await alertRepository.CountByUserIdAsync(request.UserId, ct) >= alertLimitService.TotalAlertCap)
            return new CreateMetricAlertResult(CreateMetricAlertOutcome.LimitReached,
                Error: $"You have reached the maximum of {alertLimitService.TotalAlertCap} alerts.");

        if (await alertRepository.ExistsByNameAsync(request.UserId, name, null, ct))
            return new CreateMetricAlertResult(CreateMetricAlertOutcome.DuplicateName,
                Error: "You already have an alert with this name.");

        if (await alertRepository.MetricAlertExistsAsync(
                request.UserId, stockId, metricName, op, request.ThresholdValue, frequency, ct))
            return new CreateMetricAlertResult(CreateMetricAlertOutcome.DuplicateRule,
                Error: "You already have this metric alert.");

        // Enabled only if the user's tier has room; otherwise created DISABLED (the config is saved,
        // ready to enable after they upgrade / free a slot). No-sub users (limit 0) always land disabled.
        var canEnable = await alertLimitService.CanEnableMoreAsync(request.UserId, ct);

        var now = DateTime.UtcNow;
        var alert = new Alert
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            StockId = stockId,
            Type = AlertType.MetricThreshold,
            Name = name,
            IsEnabled = canEnable,
            DeliveryChannels = channels,
            MetricName = metricName,
            Operator = op,
            ThresholdValue = request.ThresholdValue,
            Frequency = frequency,
            CreatedAt = now,
            UpdatedAt = now
        };

        // The pre-checks above are the fast path; the unique indexes are the concurrency backstop.
        // If a racing create won between the checks and here, re-check to return the right 409 (not a 500).
        if (!await alertRepository.TryInsertAsync(alert, ct))
        {
            return await alertRepository.ExistsByNameAsync(request.UserId, name, null, ct)
                ? new CreateMetricAlertResult(CreateMetricAlertOutcome.DuplicateName,
                    Error: "You already have an alert with this name.")
                : new CreateMetricAlertResult(CreateMetricAlertOutcome.DuplicateRule,
                    Error: "You already have this metric alert.");
        }

        return new CreateMetricAlertResult(CreateMetricAlertOutcome.Created, alert.Id, CreatedDisabled: !canEnable);

        static CreateMetricAlertResult Invalid(string error) =>
            new(CreateMetricAlertOutcome.InvalidInput, Error: error);
    }
}
