namespace VirtualEconomyIndex.Web.Components.Pagination;

/// <summary>One entry of the pagination bar, computed by <see cref="PaginationBuilder"/>.</summary>
/// <param name="Kind">What the entry is.</param>
/// <param name="PageNumber">The page the entry links to; 0 for an ellipsis.</param>
/// <param name="Url">The URL of that page; <c>null</c> for an ellipsis.</param>
/// <param name="IsCurrent">True only for the page being shown.</param>
public sealed record PaginationEntry(PaginationEntryKind Kind, int PageNumber, string? Url, bool IsCurrent);
