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

    /// <summary>The highest price steps are joined until this many items stand behind the first price that can be chosen.</summary>
    [Range(1, 1000)]
    public int MinimumPriceChoiceItems { get; set; } = 24;

    /// <summary>The most prices to choose from; the cheapest steps are joined.</summary>
    [Range(2, 12)]
    public int PriceChoiceCount { get; set; } = 6;

    /// <summary>How many kinds are seen at once; the others stand behind "More".</summary>
    [Range(1, 100)]
    public int VisibleCategoryCount { get; set; } = 9;
}
