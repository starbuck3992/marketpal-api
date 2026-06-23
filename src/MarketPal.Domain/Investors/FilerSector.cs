using MarketPal.Domain.Common;

namespace MarketPal.Domain.Investors;

public class FilerSector : BaseEntity
{
    public Guid FilerId { get; set; }
    public Filer? Filer { get; set; }

    public int Year { get; set; }
    public int Quarter { get; set; }

    public required string IndustryTitle { get; set; }

    public decimal Weight { get; set; }
    public decimal LastWeight { get; set; }
    public decimal ChangeInWeight { get; set; }
    public decimal? Performance { get; set; }
}
