using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using MarketPal.Application.Common.Interfaces;

namespace MarketPal.Infrastructure.ExternalApis.Wikipedia;

/// <summary>
/// Wikipedia lookup for investor portraits. Only used by the one-off photo
/// enricher — never on a request path.
///
/// Plain title lookup is unsafe for common names (the primary "Howard Marks"
/// article is a drug smuggler, "Chase Coleman" an actor), so this searches,
/// then accepts a candidate only when BOTH hold:
///   1. the article title contains the person's surname, and
///   2. the article description/extract reads finance-related.
/// A miss returns null — an initials avatar beats a wrong face.
/// </summary>
public partial class WikipediaClient : IWikipediaClient
{
    private const int SearchLimit = 5;

    [GeneratedRegex(
        @"invest|hedge fund|fund manager|financ|capital|asset manag|private equity|billionaire|business|trader|holding company|conglomerate",
        RegexOptions.IgnoreCase)]
    private static partial Regex FinanceKeywords();

    private readonly HttpClient _httpClient;

    public WikipediaClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<WikipediaImage?> GetLeadImageAsync(string title, CancellationToken ct = default)
    {
        var name = title.Trim();
        var surname = name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[^1];

        // Two passes: a plain search usually surfaces the right article among the
        // top hits ("Howard Marks (investor)"); the "investor"-qualified retry
        // catches names whose plain results are dominated by unrelated people.
        foreach (var query in new[] { name, $"{name} investor" })
        {
            var candidates = await SearchTitlesAsync(query, ct);
            foreach (var candidate in candidates)
            {
                if (!candidate.Contains(surname, StringComparison.OrdinalIgnoreCase)) continue;

                var image = await GetValidatedSummaryImageAsync(candidate, ct);
                if (image is not null) return image;
            }
        }

        return null;
    }

    private async Task<List<string>> SearchTitlesAsync(string query, CancellationToken ct)
    {
        var url = $"/w/api.php?action=query&list=search&srsearch={Uri.EscapeDataString(query)}&srlimit={SearchLimit}&format=json";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var result = await response.Content.ReadFromJsonAsync<WikipediaSearchResponseDto>(ct);
            return result?.Query?.Search?
                .Select(s => s.Title)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t!)
                .ToList() ?? [];
        }
        catch
        {
            return [];
        }
    }

    private async Task<WikipediaImage?> GetValidatedSummaryImageAsync(string title, CancellationToken ct)
    {
        var encoded = Uri.EscapeDataString(title.Replace(' ', '_'));
        var url = $"/api/rest_v1/page/summary/{encoded}?redirect=true";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var summary = await response.Content.ReadFromJsonAsync<WikipediaSummaryResponseDto>(ct);
            if (summary is null) return null;

            if (summary.Type != "standard") return null;
            if (string.IsNullOrWhiteSpace(summary.Thumbnail?.Source)) return null;

            // Identity gate: the short description ("American investor and writer")
            // is precise — validate against it when present. The long extract is only
            // a fallback: matching it too eagerly let a politician through because his
            // article mentioned "business" somewhere.
            var identity = string.IsNullOrWhiteSpace(summary.Description)
                ? summary.Extract ?? string.Empty
                : summary.Description;
            if (!FinanceKeywords().IsMatch(identity)) return null;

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
    public string? Description { get; set; }
    public string? Extract { get; set; }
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

internal class WikipediaSearchResponseDto
{
    public WikipediaSearchQueryDto? Query { get; set; }
}

internal class WikipediaSearchQueryDto
{
    public List<WikipediaSearchResultDto>? Search { get; set; }
}

internal class WikipediaSearchResultDto
{
    public string? Title { get; set; }
}
