namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <param name="ConfirmPath">The path of the page with the token. The dispatcher erases the payload once the message has left.</param>
public sealed record NewsletterConfirmationPayload(string ConfirmPath);
