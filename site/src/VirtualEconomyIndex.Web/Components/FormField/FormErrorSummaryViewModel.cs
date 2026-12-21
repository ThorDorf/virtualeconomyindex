namespace VirtualEconomyIndex.Web.Components.FormField;

/// <summary>The values the error summary markup is written from.</summary>
/// <param name="Title">The heading of the summary.</param>
/// <param name="Entries">One entry per field that has an error, in the order of <c>ModelState</c>.</param>
public sealed record FormErrorSummaryViewModel(string Title, IReadOnlyList<FormErrorSummaryEntry> Entries);
