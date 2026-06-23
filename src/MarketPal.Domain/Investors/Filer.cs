using MarketPal.Domain.Common;

namespace MarketPal.Domain.Investors;

public class Filer : BaseEntity
{
    public required string Cik { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }

    public string? SicCode { get; set; }
    public string? WebsiteUrl { get; set; }

    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;

    public decimal? AssetsUnderManagement { get; set; }
    public string? LastQuarter { get; set; }

    public DateTime? LastSyncedAt { get; set; }
    public string? LatestSyncStatus { get; set; }

    public FilerPerformance? Performance { get; set; }
    public List<FilerHolding> Holdings { get; set; } = [];
    public List<FilerSector> Sectors { get; set; } = [];
    public List<Person> Persons { get; set; } = [];
}
