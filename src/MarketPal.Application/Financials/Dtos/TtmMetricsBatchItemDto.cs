namespace MarketPal.Application.Financials.Dtos;

/// <summary>
/// One entry in a batch TTM response. <see cref="Data"/> is null when the stock exists
/// but has no TTM rows yet.
/// </summary>
public record TtmMetricsBatchItemDto(string Ticker, TtmMetricsDto? Data);
