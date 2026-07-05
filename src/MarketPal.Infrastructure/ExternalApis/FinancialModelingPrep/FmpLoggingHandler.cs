using Microsoft.Extensions.Logging;

namespace MarketPal.Infrastructure.ExternalApis.FinancialModelingPrep;

/// <summary>
/// Logs every non-success FMP response. The client convention deliberately swallows
/// failures into empty results (handlers stay resilient), which made quota exhaustion
/// (429/402) indistinguishable from "no data" in operations — this makes it visible
/// in one place without touching that convention or any client method.
/// </summary>
public class FmpLoggingHandler(ILogger<FmpLoggingHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        var response = await base.SendAsync(request, ct);

        if (!response.IsSuccessStatusCode)
        {
            // Path only — the query string carries the API key.
            logger.LogWarning(
                "FMP returned {StatusCode} for {Path} — the caller will see an empty result (check quota/plan if unexpected)",
                (int)response.StatusCode, request.RequestUri?.AbsolutePath);
        }

        return response;
    }
}
