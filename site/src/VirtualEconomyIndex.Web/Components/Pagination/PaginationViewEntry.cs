namespace VirtualEconomyIndex.Web.Components.Pagination;

/// <summary>One entry as the view prints it: the page number already formatted by <c>IDisplayFormatter</c>.</summary>
/// <param name="Kind">What the entry is.</param>
/// <param name="Label">The formatted page number; empty for an ellipsis.</param>
/// <param name="Url">The URL of the page; <c>null</c> for an ellipsis.</param>
/// <param name="IsCurrent">True only for the page being shown.</param>
public sealed record PaginationViewEntry(PaginationEntryKind Kind, string Label, string? Url, bool IsCurrent);
