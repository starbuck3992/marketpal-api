using MarketPal.Domain.Common;

namespace MarketPal.Domain.Market;

public class StockQuote : BaseEntity
{
    public Guid StockId { get; set; }
    public decimal Price { get; set; }
    public decimal Change { get; set; }
    public decimal DayLow { get; set; }
    public decimal DayHigh { get; set; }
    public decimal ChangePct { get; set; }
    public decimal MarketCap { get; set; }
    public decimal? YearLow { get; set; }
    public decimal? YearHigh { get; set; }
    // Approximated as MarketCap / Price during import (FMP's stable quote/profile
    // endpoints don't supply it); replace with a real source if precision matters.
    public decimal? SharesOutstanding { get; set; }
    
    // Navigation property
    public Stock Stock { get; set; } = null!;
}