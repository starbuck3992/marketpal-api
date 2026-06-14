using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Notable;

public class InvestorPortfolio : BaseEntity
{
    public Guid NotableInvestorId { get; set; }
    public NotableInvestor? NotableInvestor { get; set; }

    public int Year { get; set; }
    public int Quarter { get; set; }

    public required string Cusip { get; set; }
    public string? Symbol { get; set; }
    public Guid? StockId { get; set; }
    public Stock? Stock { get; set; }

    public required string NameOfIssuer { get; set; }

    public long Shares { get; set; }
    public long ValueUsd { get; set; }
    public string? PutCallShare { get; set; }

    public decimal WeightPct { get; set; }
    public decimal? ChangeQoQPct { get; set; }
    public bool IsNew { get; set; }
    public bool IsSoldOut { get; set; }
    public string? FirstAddedQuarter { get; set; }
}
