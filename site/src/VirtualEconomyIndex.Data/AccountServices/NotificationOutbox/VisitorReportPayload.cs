namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>The visitors of some days in finished words, for the owner's email and the owner's page.</summary>
/// <param name="Subject">The subject of the email.</param>
/// <param name="Number">The number of visits, shown large.</param>
/// <param name="Heading">What the number is.</param>
/// <param name="Lead">One or two short sentences: how it compares, and what was left out.</param>
/// <param name="Sections">The lists.</param>
/// <param name="Footer">How far the numbers can be trusted.</param>
/// <param name="PageUrl">The page with the same numbers.</param>
public sealed record VisitorReportPayload(string Subject, string Number, string Heading, string Lead, IReadOnlyList<VisitorReportSection> Sections, string Footer, string PageUrl);
