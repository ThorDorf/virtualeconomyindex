namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>One rendered notification.</summary>
/// <param name="RecipientAddress">Where it goes.</param>
/// <param name="Subject">The subject line.</param>
/// <param name="TextBody">The plain text.</param>
/// <param name="HtmlBody">The same as HTML.</param>
/// <param name="DeduplicationKey">A repeated send with the same key reaches the recipient once, when the provider supports it.</param>
/// <param name="UnsubscribeUrl">Only for email that somebody subscribed to: the address behind the unsubscribe button of the mail program.</param>
/// <param name="IsNewsletter">True for the weekly email, which has a sender address of its own.</param>
public sealed record NotificationMessage(string RecipientAddress, string Subject, string TextBody, string HtmlBody, string DeduplicationKey = "", string? UnsubscribeUrl = null, bool IsNewsletter = false);
