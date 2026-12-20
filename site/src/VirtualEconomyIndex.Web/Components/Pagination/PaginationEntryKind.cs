namespace VirtualEconomyIndex.Web.Components.Pagination;

/// <summary>The kinds of entry in a pagination bar.</summary>
public enum PaginationEntryKind
{
    /// <summary>The link to the previous page, omitted on the first page.</summary>
    Previous,

    /// <summary>A link to a page number, the current one included.</summary>
    Page,

    /// <summary>A gap where page numbers are skipped; not interactive.</summary>
    Ellipsis,

    /// <summary>The link to the next page, omitted on the last page.</summary>
    Next,
}
