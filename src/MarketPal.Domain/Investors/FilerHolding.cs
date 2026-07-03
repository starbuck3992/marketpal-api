using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Investors;

public class FilerHolding : BaseEntity
{
    public Guid FilerId { get; set; }
    public Filer? Filer { get; set; }

    public int Year { get; set; }
    public int Quarter { get; set; }

    public required string Cusip { get; set; }
    public string? Symbol { get; set; }
    public Guid? StockId { get; set; }
    public Stock? Stock { get; set; }

    public required string NameOfIssuer { get; set; }
    public required string PutCallShare { get; set; }

    public decimal Shares { get; set; }
    public decimal ValueUsd { get; set; }

    public decimal WeightPct { get; set; }
    public decimal? LastWeightPct { get; set; }
    public decimal? ChangeInWeightPct { get; set; }

    public bool? IsNew { get; set; }
    public bool? IsSoldOut { get; set; }
    public string? FirstAddedQuarter { get; set; }
    public int? HoldingPeriodQuarters { get; set; }

    public decimal? OwnershipPct { get; set; }
    public decimal? ChangeInOwnershipPct { get; set; }
    public decimal? AvgPricePaid { get; set; }
    // Security price at the quarter-end date, straight from FMP (13F filings don't
    // carry prices themselves). Exposed to the FE as "reportedPrice".
    public decimal? QuarterEndPrice { get; set; }

    public decimal? SharesDelta { get; set; }
    public string? Action { get; set; }
}
