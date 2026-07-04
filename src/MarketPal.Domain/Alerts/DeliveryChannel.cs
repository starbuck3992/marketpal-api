namespace MarketPal.Domain.Alerts;

/// <summary>
/// How a fired alert is delivered. An alert may select more than one channel; the set is
/// stored as a comma-separated string on <see cref="Alert.DeliveryChannels"/>.
/// Delivery itself is built in a later card — this is a stored preference only.
/// </summary>
public enum DeliveryChannel
{
    Email,
    Discord
}
