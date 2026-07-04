using MarketPal.Domain.Alerts;
using MarketPal.Domain.Market;

namespace MarketPal.Application.Tests.Alerts;

/// <summary>Builds minimal Alert/Stock fixtures for the alerts unit tests.</summary>
internal static class AlertTestFactory
{
    public static Stock StockWith(string ticker, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Ticker = ticker,
        Name = $"{ticker} Inc.",
        Exchange = "NASDAQ",
        ExchangeFullName = "NASDAQ Global Select",
        Currency = "USD",
        Sector = "Technology",
        Industry = "Software",
        Country = "US"
    };

    public static Alert MetricAlert(Guid userId, Stock stock, string name = "My metric alert") => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        StockId = stock.Id,
        Stock = stock,
        Type = AlertType.MetricThreshold,
        Name = name,
        IsEnabled = true,
        DeliveryChannels = "Email,Discord",
        MetricName = "Revenue",
        Operator = AlertOperator.GreaterThan,
        ThresholdValue = 1_000_000_000m,
        Frequency = AlertFrequency.Annual,
        CreatedAt = new DateTime(2026, 1, 1),
        UpdatedAt = new DateTime(2026, 1, 1)
    };

    public static Alert ReportAlert(Guid userId, Stock stock, string name = "Earnings alert") => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        StockId = stock.Id,
        Stock = stock,
        Type = AlertType.ReportEvent,
        Name = name,
        IsEnabled = true,
        DeliveryChannels = "Email",
        EventType = ReportEventType.Earnings,
        CreatedAt = new DateTime(2026, 1, 2),
        UpdatedAt = new DateTime(2026, 1, 2)
    };
}
