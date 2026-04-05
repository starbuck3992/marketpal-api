using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class InsiderTrade : BaseEntity
{
    public Guid StockId { get; set; }
    public required DateTime FilingDate { get; set; }
    public required DateTime TransactionDate { get; set; }
    public required string ReportingCik { get; set; }
    public string? CompanyCik { get; set; }
    public required string TransactionType { get; set; }
    public decimal SecuritiesOwned { get; set; }
    public required string ReportingName { get; set; }
    public required string TypeOfOwner { get; set; }
    public required string AcquisitionOrDisposition { get; set; }
    public required string DirectOrIndirect { get; set; }
    public required string FormType { get; set; }
    public decimal SecuritiesTransacted { get; set; }
    public decimal Price { get; set; }
    public string? SecurityName { get; set; }
    public required string Url { get; set; }

    // Navigation
    public Stock Stock { get; set; } = null!;
}
