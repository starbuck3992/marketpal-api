using System.Security.Claims;
using MarketPal.Application.Usage.Commands.RecordUsageEvent;
using MediatR;

namespace MarketPal.Api.Middleware;

/// <summary>
/// Records one <c>usage_events</c> row per served API request — the matched route template
/// (e.g. <c>"GET /stocks/{ticker}"</c>) plus the authenticated user — so usage can later be
/// aggregated into daily / weekly / monthly stats.
///
/// Registered after authentication + authorization, so:
///   - the user (if any) is known,
///   - only matched, authorized, served requests reach here (401/403 short-circuit upstream).
///
/// Logging is best-effort: a failure here is swallowed and never affects the response.
///
/// NOTE: the write is synchronous on the request scope. Fine at current volume; if request
/// rate grows, move this to a buffered/background writer (Channel + IHostedService) so the
/// insert is off the hot path.
/// </summary>
public class UsageLoggingMiddleware(RequestDelegate next, ILogger<UsageLoggingMiddleware> logger)
{
    private static readonly string[] IgnoredPrefixes = ["/health", "/scalar", "/openapi"];

    public async Task InvokeAsync(HttpContext context, ISender sender)
    {
        await next(context);

        try
        {
            if (!ShouldLog(context)) return;

            var routeEndpoint = context.GetEndpoint() as RouteEndpoint;
            var template = routeEndpoint?.RoutePattern.RawText?.TrimStart('/');
            if (string.IsNullOrEmpty(template)) return;

            var usageType = $"{context.Request.Method} /{template}";

            Guid? userId = Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : null;

            // CancellationToken.None — record the event even if the client disconnected.
            await sender.Send(new RecordUsageEventCommand(userId, usageType, null), CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to record usage event for {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
    }

    private static bool ShouldLog(HttpContext context)
    {
        // Only log requests that matched a real endpoint.
        if (context.GetEndpoint() is null) return false;

        // Skip CORS preflight and HEAD probes — not real usage.
        var method = context.Request.Method;
        if (HttpMethods.IsOptions(method) || HttpMethods.IsHead(method)) return false;

        // Skip docs / health infrastructure endpoints.
        var path = context.Request.Path;
        foreach (var prefix in IgnoredPrefixes)
            if (path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

        return true;
    }
}
