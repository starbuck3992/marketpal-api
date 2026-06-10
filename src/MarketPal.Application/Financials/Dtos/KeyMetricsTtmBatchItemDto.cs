namespace MarketPal.Application.Financials.Dtos;

/// <summary>
/// One entry in a batch key-metrics-TTM response. <see cref="Data"/> is null when the
/// stock exists but has no TTM row yet.
/// </summary>
public record KeyMetricsTtmBatchItemDto(string Ticker, KeyMetricsTtmDto? Data);
