namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>One list of a visitor report.</summary>
public sealed record VisitorReportSection(string Title, IReadOnlyList<VisitorReportRow> Rows);
