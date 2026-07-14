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
/// </summary>
public class ResendEmailSender : IEmailSender
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly string _fromAddress;

    public ResendEmailSender(HttpClient httpClient, IConfiguration configuration)
    {
        var apiKey = configuration["Resend:ApiKey"]
                     ?? throw new InvalidOperationException("Resend:ApiKey is not configured.");
        _fromAddress = configuration["Resend:FromAddress"]
                       ?? throw new InvalidOperationException("Resend:FromAddress is not configured.");

        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<DeliveryAttempt> SendAsync(
        string toEmail, string subject, string html, string idempotencyKey, CancellationToken ct = default)
    {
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
            return response.StatusCode == HttpStatusCode.TooManyRequests || status >= 500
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
