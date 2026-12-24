using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>
/// The <c>AllItemsList</c> configuration section. The defaults are the values of data model section 7 (row <c>AllItemsPage</c>).
/// <see cref="PageSize"/> must equal the page size of <c>AllItemsPageQuery</c>, which reads the same number.
/// </summary>
public sealed class AllItemsListOptions
{
    public const string SectionName = "AllItemsList";

    /// <summary>The number of items on one page.</summary>
    [Range(1, 1000)]
    public int PageSize { get; set; } = 500;

    /// <summary>The highest price steps are joined until this many items stand under the first heading.</summary>
    [Range(1, 1000)]
    public int MinimumOpeningItems { get; set; } = 24;
}
