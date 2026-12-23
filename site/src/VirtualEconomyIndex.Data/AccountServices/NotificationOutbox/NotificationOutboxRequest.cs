using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>One notification to queue.</summary>
/// <param name="UserIdentifier">The account it belongs to, or null for an address without one.</param>
/// <param name="ChannelType">How it is sent.</param>
/// <param name="RecipientAddress">Where it is sent.</param>
/// <param name="TemplateName">One of <see cref="NotificationTemplateNames"/>.</param>
/// <param name="Payload">The values of the template, stored as JSON with camel case names.</param>
/// <param name="DeduplicationKey">The same key is never queued twice.</param>
/// <param name="NotBeforeUtc">The earliest time to send, or null for now.</param>
public sealed record NotificationOutboxRequest(
    long? UserIdentifier,
    NotificationChannelType ChannelType,
    string RecipientAddress,
    string TemplateName,
    object Payload,
    string DeduplicationKey,
    DateTime? NotBeforeUtc = null);
