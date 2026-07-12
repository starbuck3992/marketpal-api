namespace MarketPal.Application.Common.Interfaces;

public interface IWikipediaClient
{
    /// <summary>
    /// Portrait/lead image for a Wikipedia article matching the given title (person or
    /// institution name). Null when there is no article, the title is ambiguous
    /// (disambiguation page), or the article has no image.
    /// </summary>
    Task<WikipediaImage?> GetLeadImageAsync(string title, CancellationToken ct = default);
}

public record WikipediaImage(
    string ImageUrl,
    string PageUrl,
    string PageTitle);
