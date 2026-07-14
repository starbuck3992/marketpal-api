namespace MarketPal.Application.Common.Models;

/// <summary>A Discord DM rendered as one embed. Vendor-neutral shape — mapped to the embed JSON in Infrastructure.</summary>
public record DiscordDmMessage(
    string Title,
    string Description,
    List<DiscordDmField> Fields);

public record DiscordDmField(string Name, string Value);
