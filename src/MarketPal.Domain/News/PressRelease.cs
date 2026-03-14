using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.News;

public class PressRelease : BaseEntity
{
    public Guid StockId { get; set; }
    public required string Title { get; set; }
    public required string Url { get; set; }
    public required DateTime PublishedDate { get; set; }
    public required string Publisher { get; set; }
    public required string Site { get; set; }
    public string? Text { get; set; }
    public string? Image { get; set; }

    // Navigation
    public Stock Stock { get; set; } = null!;
}
