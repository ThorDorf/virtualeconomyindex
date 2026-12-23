namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>One finished weekly email for one reader.</summary>
public sealed record WeeklyEmailPayload(string Subject, string TextBody, string HtmlBody, string? UnsubscribeUrl);
