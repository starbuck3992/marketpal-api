using MarketPal.Domain.Common;

namespace MarketPal.Domain.Investors;

public class Person : BaseEntity
{
    public required string Slug { get; set; }
    public required string Name { get; set; }

    public Guid PrimaryFilerId { get; set; }
    public Filer? PrimaryFiler { get; set; }

    public string? Role { get; set; }

    public string? Style { get; set; }
    public string? StyleLabel { get; set; }
    public string? Bio { get; set; }
    public string? BioCs { get; set; }

    // Portrait URL (hotlinked, same pattern as Stock.LogoUrl) + its license credit.
    // Filled by the Wikipedia enricher or overridden via the seed; FE falls back to initials.
    public string? PhotoUrl { get; set; }
    public string? PhotoAttribution { get; set; }
}
