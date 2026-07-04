using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using MediatR;

namespace MarketPal.Application.Alerts.Commands.CreateMetricAlert;

public class CreateMetricAlertHandler(IStockRepository stockRepository, IAlertRepository alertRepository)
    : IRequestHandler<CreateMetricAlertCommand, CreateMetricAlertResult>
{
    private const int MaxNameLength = 100;
    private const int MaxAlertsPerUser = 100;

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

        var ticker = request.Ticker?.Trim().ToUpper() ?? string.Empty;
        var tickerToId = await stockRepository.GetTickerIdMapAsync([ticker], ct);
        if (!tickerToId.TryGetValue(ticker, out var stockId))
            return Invalid($"Unknown ticker '{request.Ticker}'.");

        if (await alertRepository.CountByUserIdAsync(request.UserId, ct) >= MaxAlertsPerUser)
            return new CreateMetricAlertResult(CreateMetricAlertOutcome.LimitReached,
                Error: $"You have reached the maximum of {MaxAlertsPerUser} alerts.");

        if (await alertRepository.ExistsByNameAsync(request.UserId, name, null, ct))
            return new CreateMetricAlertResult(CreateMetricAlertOutcome.DuplicateName,
                Error: "You already have an alert with this name.");

        if (await alertRepository.MetricAlertExistsAsync(
                request.UserId, stockId, metricName, op, request.ThresholdValue, frequency, ct))
            return new CreateMetricAlertResult(CreateMetricAlertOutcome.DuplicateRule,
                Error: "You already have this metric alert.");

        var now = DateTime.UtcNow;
        var alert = new Alert
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            StockId = stockId,
            Type = AlertType.MetricThreshold,
            Name = name,
            IsEnabled = true,
            DeliveryChannels = channels,
            MetricName = metricName,
            Operator = op,
            ThresholdValue = request.ThresholdValue,
            Frequency = frequency,
            CreatedAt = now,
            UpdatedAt = now
        };

        alertRepository.Add(alert);
        await alertRepository.SaveChangesAsync(ct);

        return new CreateMetricAlertResult(CreateMetricAlertOutcome.Created, alert.Id);

        static CreateMetricAlertResult Invalid(string error) =>
            new(CreateMetricAlertOutcome.InvalidInput, Error: error);
    }
}
