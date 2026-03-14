using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class RevenueGeographicSegmentation : BaseEntity
{
    public Guid StockId { get; set; }
    public required DateOnly Date { get; set; }
    public required string Period { get; set; }
    public int FiscalYear { get; set; }
    public string? ReportedCurrency { get; set; }
    public required string SegmentName { get; set; }
    public decimal Revenue { get; set; }

    // Navigation
    public Stock Stock { get; set; } = null!;
}
