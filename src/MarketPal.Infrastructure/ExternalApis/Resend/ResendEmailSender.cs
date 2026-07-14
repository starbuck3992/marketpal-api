using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using Microsoft.Extensions.Configuration;

namespace MarketPal.Infrastructure.ExternalApis.Resend;

/// <summary>
/// Transactional email via Resend (https://resend.com) — one POST per email. The Idempotency-Key
/// header makes a crash-replay of the same attempt a no-op on Resend's side. Error strings carry
/// only HTTP status / error names, never the recipient or body (no-PII rule).
///
/// Email is an OPTIONAL channel during rollout: if Resend isn't fully configured, sends return a
/// transient failure (the fire stays Pending and delivers once the key is added) instead of crashing
/// the delivery job. This is a deliberate, documented exception to the fail-fast rule in
/// third-party-integration.md §3 — a not-yet-configured optional channel must not take the whole
/// worker down (the Discord channel still delivers).
/// </summary>
public class ResendEmailSender : IEmailSender
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly string? _fromAddress;
    private readonly bool _configured;

    public ResendEmailSender(HttpClient httpClient, IConfiguration configuration)
    {
        var apiKey = configuration["Resend:ApiKey"];
        _fromAddress = configuration["Resend:FromAddress"];
        _httpClient = httpClient;

        _configured = !string.IsNullOrEmpty(apiKey) && !string.IsNullOrEmpty(_fromAddress);
        if (_configured)
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<DeliveryAttempt> SendAsync(
        string toEmail, string subject, string html, string idempotencyKey, CancellationToken ct = default)
    {
        // Not set up yet → transient so the fire waits (Pending) rather than failing permanently.
        if (!_configured)
            return DeliveryAttempt.Transient("Resend not configured");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/emails");
            request.Headers.Add("Idempotency-Key", idempotencyKey);
            request.Content = JsonContent.Create(new
            {
                from = _fromAddress,
                to = new[] { toEmail },
                subject,
                html
            }, options: JsonOptions);

            using var response = await _httpClient.SendAsync(request, ct);

            if (response.IsSuccessStatusCode) return DeliveryAttempt.Ok;

            var status = (int)response.StatusCode;

            // Idempotency-key conflict: Resend already accepted a send under this key → treat as delivered.
            if (response.StatusCode == HttpStatusCode.Conflict) return DeliveryAttempt.Ok;

            // 401/403 (missing/rotated key, unverified domain) are recoverable config errors — keep the fire
            // Pending until ops fixes it, mirroring the Discord bot-token choice. 400/422 (bad recipient) stay
            // permanent. The Idempotency-Key makes every retry safe.
            return status is 429 or 401 or 403 || status >= 500
                ? DeliveryAttempt.Transient($"Resend HTTP {status}")
                : DeliveryAttempt.Permanent($"Resend HTTP {status}");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw; // the job itself is being cancelled — don't swallow that
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Network trouble / client timeout — worth retrying later.
            return DeliveryAttempt.Transient($"Resend request failed: {ex.GetType().Name}");
        }
    }
}
