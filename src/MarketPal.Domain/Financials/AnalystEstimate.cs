using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class AnalystEstimate : BaseEntity
{
    public Guid StockId { get; set; }
    public required DateOnly Date { get; set; }
    public required string Period { get; set; }
    public int FiscalYear { get; set; }
    public decimal RevenueLow { get; set; }
    public decimal RevenueHigh { get; set; }
    public decimal RevenueAvg { get; set; }
    public decimal EbitdaLow { get; set; }
    public decimal EbitdaHigh { get; set; }
    public decimal EbitdaAvg { get; set; }
    public decimal EbitLow { get; set; }
    public decimal EbitHigh { get; set; }
    public decimal EbitAvg { get; set; }
    public decimal NetIncomeLow { get; set; }
    public decimal NetIncomeHigh { get; set; }
    public decimal NetIncomeAvg { get; set; }
    public decimal SgaExpenseLow { get; set; }
    public decimal SgaExpenseHigh { get; set; }
    public decimal SgaExpenseAvg { get; set; }
    public decimal EpsAvg { get; set; }
    public decimal EpsHigh { get; set; }
    public decimal EpsLow { get; set; }
    public int NumAnalystsRevenue { get; set; }
    public int NumAnalystsEps { get; set; }

    // Navigation
    public Stock Stock { get; set; } = null!;
}
