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
}
