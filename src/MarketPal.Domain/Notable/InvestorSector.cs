using MarketPal.Domain.Common;

namespace MarketPal.Domain.Notable;

public class InvestorSector : BaseEntity
{
    public Guid NotableInvestorId { get; set; }
    public NotableInvestor? NotableInvestor { get; set; }

    public int Year { get; set; }
    public int Quarter { get; set; }

    public required string IndustryTitle { get; set; }
    public string? IndustryTitleCs { get; set; }

    public decimal Weight { get; set; }
    public decimal LastWeight { get; set; }
    public decimal ChangeInWeight { get; set; }
    public decimal? Performance { get; set; }
}
