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
    
    // Navigation property
    public Stock Stock { get; set; } = null!;
}