using MarketPal.Domain.Common;

namespace MarketPal.Domain.Investors;

/// <summary>
/// A detected 13F filing event for a tracked filer — powers the "X just filed"
/// dashboard highlights and triggers the automatic holdings resync. One row per
/// (filer, reported quarter); amendments (13F-HR/A) update the row in place.
/// </summary>
public class FilerFiling : BaseEntity
{
    public Guid FilerId { get; set; }
    public Filer? Filer { get; set; }

    /// <summary>Quarter the filing reports on (period of report), not when it was filed.</summary>
    public int Year { get; set; }
    public int Quarter { get; set; }

    public DateTime? FilingDate { get; set; }
    public DateTime? AcceptedDate { get; set; }
    public required string FormType { get; set; }
}
