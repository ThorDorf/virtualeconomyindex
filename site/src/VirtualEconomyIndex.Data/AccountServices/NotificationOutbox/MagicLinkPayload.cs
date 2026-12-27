namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>The values of <see cref="NotificationTemplateNames.MagicLink"/>.</summary>
/// <param name="ConfirmPath">The path of the sign-in page with the token. The dispatcher erases the payload once the message has left.</param>
/// <param name="ExpiryMinutes">How long the link works.</param>
/// <param name="ExpiresAtUtc">After this time the message is no longer worth sending.</param>
/// <param name="Alert">The alert that the link also saves, or null.</param>
public sealed record MagicLinkPayload(string ConfirmPath, int ExpiryMinutes, DateTime ExpiresAtUtc, MagicLinkAlert? Alert = null);
