using MarketPal.Domain.Common;

namespace MarketPal.Domain.Market;

public class CompanyProfile : BaseEntity
{
    public Guid StockId { get; set; }
    public string? Description { get; set; }
    public string? DescriptionCs { get; set; }
    public string? Ceo { get; set; }
    public string? Website { get; set; }
    public int? Employees { get; set; }
    
    // Navigation property
    public Stock Stock { get; set; } = null!;
}