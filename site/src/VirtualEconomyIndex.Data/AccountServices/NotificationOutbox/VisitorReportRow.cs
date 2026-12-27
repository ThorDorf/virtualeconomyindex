namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>One line of a visitor report: a name, its number, a smaller note, and the page it is about.</summary>
public sealed record VisitorReportRow(string Name, string Value, string? Note = null, string? Url = null);
