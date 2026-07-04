using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using MediatR;

namespace MarketPal.Application.Alerts.Commands.CreateReportAlert;

public class CreateReportAlertHandler(IStockRepository stockRepository, IAlertRepository alertRepository)
    : IRequestHandler<CreateReportAlertCommand, CreateReportAlertResult>
{
    private const int MaxNameLength = 100;
    private const int MaxAlertsPerUser = 100;

    public async Task<CreateReportAlertResult> Handle(CreateReportAlertCommand request, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            return Invalid("Name is required and must be 1-100 characters.");

        if (!Enum.TryParse<ReportEventType>(request.EventType?.Trim(), ignoreCase: true, out var eventType) || !Enum.IsDefined(eventType))
            return Invalid("Event type must be one of: Earnings, Insider.");

        if (!DeliveryChannelParser.TryNormalize(request.DeliveryChannels, out var channels, out var channelError))
            return Invalid(channelError!);

        var ticker = request.Ticker?.Trim().ToUpper() ?? string.Empty;
        var tickerToId = await stockRepository.GetTickerIdMapAsync([ticker], ct);
        if (!tickerToId.TryGetValue(ticker, out var stockId))
            return Invalid($"Unknown ticker '{request.Ticker}'.");

        if (await alertRepository.CountByUserIdAsync(request.UserId, ct) >= MaxAlertsPerUser)
            return new CreateReportAlertResult(CreateReportAlertOutcome.LimitReached,
                Error: $"You have reached the maximum of {MaxAlertsPerUser} alerts.");

        if (await alertRepository.ExistsByNameAsync(request.UserId, name, null, ct))
            return new CreateReportAlertResult(CreateReportAlertOutcome.DuplicateName,
                Error: "You already have an alert with this name.");

        if (await alertRepository.ReportAlertExistsAsync(request.UserId, stockId, eventType, ct))
            return new CreateReportAlertResult(CreateReportAlertOutcome.DuplicateRule,
                Error: "You already have this report alert.");

        var now = DateTime.UtcNow;
        var alert = new Alert
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            StockId = stockId,
            Type = AlertType.ReportEvent,
            Name = name,
            IsEnabled = true,
            DeliveryChannels = channels,
            EventType = eventType,
            CreatedAt = now,
            UpdatedAt = now
        };

        alertRepository.Add(alert);
        await alertRepository.SaveChangesAsync(ct);

        return new CreateReportAlertResult(CreateReportAlertOutcome.Created, alert.Id);

        static CreateReportAlertResult Invalid(string error) =>
            new(CreateReportAlertOutcome.InvalidInput, Error: error);
    }
}
