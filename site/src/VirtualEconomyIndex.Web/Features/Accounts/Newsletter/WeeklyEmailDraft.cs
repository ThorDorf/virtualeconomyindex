namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>The email as stored: the same for every reader, with places left for the watchlist and the unsubscribe link.</summary>
public sealed record WeeklyEmailDraft(string Subject, string TextBody, string HtmlBody);
