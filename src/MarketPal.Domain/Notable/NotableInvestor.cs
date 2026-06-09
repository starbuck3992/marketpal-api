using MarketPal.Domain.Common;

namespace MarketPal.Domain.Notable;

public class NotableInvestor : BaseEntity
{
    public required string Cik { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public required string FundName { get; set; }
    public required string Style { get; set; }

    public string? StyleLabel { get; set; }
    public string? Bio { get; set; }
    public string? BioCs { get; set; }
    public string? AvatarColor { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsPublic { get; set; } = true;
    public DateTime? LastSyncedAt { get; set; }

    // Navigation
    public InvestorPerformance? Performance { get; set; }
    public List<InvestorPortfolio> Portfolios { get; set; } = [];
    public List<InvestorSector> Sectors { get; set; } = [];
}
