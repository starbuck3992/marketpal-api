using System.Net.Http.Json;
using System.Text.Json.Serialization;
using MarketPal.Application.Common.Interfaces;

namespace MarketPal.Infrastructure.ExternalApis.Wikipedia;

/// <summary>
/// Thin client over Wikipedia's REST summary endpoint. Only used by the one-off
/// photo enricher — never on a request path.
/// </summary>
public class WikipediaClient : IWikipediaClient
{
    private readonly HttpClient _httpClient;

    public WikipediaClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<WikipediaImage?> GetLeadImageAsync(string title, CancellationToken ct = default)
    {
        var encoded = Uri.EscapeDataString(title.Trim().Replace(' ', '_'));
        var url = $"/api/rest_v1/page/summary/{encoded}?redirect=true";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var summary = await response.Content.ReadFromJsonAsync<WikipediaSummaryResponseDto>(ct);
            if (summary is null) return null;

            // "standard" excludes disambiguation pages — a wrong-person match is
            // worse than no photo, so ambiguous names are skipped for manual review.
            if (summary.Type != "standard") return null;
            if (string.IsNullOrWhiteSpace(summary.Thumbnail?.Source)) return null;

            return new WikipediaImage(
                ImageUrl: summary.Thumbnail.Source,
                PageUrl: summary.ContentUrls?.Desktop?.Page ?? $"https://en.wikipedia.org/wiki/{encoded}",
                PageTitle: summary.Title ?? title);
        }
        catch
        {
            return null;
        }
    }
}

internal class WikipediaSummaryResponseDto
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public WikipediaThumbnailDto? Thumbnail { get; set; }
    // Wikipedia's REST API uses snake_case for this one.
    [JsonPropertyName("content_urls")]
    public WikipediaContentUrlsDto? ContentUrls { get; set; }
}

internal class WikipediaThumbnailDto
{
    public string? Source { get; set; }
}

internal class WikipediaContentUrlsDto
{
    public WikipediaDesktopUrlsDto? Desktop { get; set; }
}

internal class WikipediaDesktopUrlsDto
{
    public string? Page { get; set; }
}
