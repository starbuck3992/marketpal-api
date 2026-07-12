using MarketPal.Domain.Alerts;

namespace MarketPal.Application.Alerts;

/// <summary>
/// Parses the request's delivery-channel tokens into the canonical comma-separated string
/// stored on <see cref="Alert.DeliveryChannels"/>. Shared by the create/update handlers.
/// </summary>
public static class DeliveryChannelParser
{
    // Only the DeliveryChannel enum values are ever valid, so a legitimate request can't exceed that count.
    private static readonly int MaxChannels = Enum.GetValues<DeliveryChannel>().Length;

    /// <summary>
    /// Validates and normalizes the channel tokens. On success, <paramref name="csv"/> holds
    /// the de-duplicated canonical CSV (e.g. "Email,Discord"). On failure, <paramref name="error"/>
    /// holds a user-facing message. At least one valid channel is required.
    /// </summary>
    public static bool TryNormalize(List<string>? tokens, out string csv, out string? error)
    {
        csv = string.Empty;
        error = null;

        if (tokens is null || tokens.Count == 0)
        {
            error = "Select at least one delivery channel (Email, Discord).";
            return false;
        }

        if (tokens.Count > MaxChannels)
        {
            error = "Too many delivery channels.";
            return false;
        }

        var parsed = new List<DeliveryChannel>();
        foreach (var token in tokens)
        {
            if (!Enum.TryParse<DeliveryChannel>(token?.Trim(), ignoreCase: true, out var channel)
                || !Enum.IsDefined(channel))
            {
                error = $"Unknown delivery channel '{token}'. Allowed: Email, Discord.";
                return false;
            }

            if (!parsed.Contains(channel)) parsed.Add(channel);
        }

        csv = string.Join(",", parsed.Select(c => c.ToString()));
        return true;
    }
}
