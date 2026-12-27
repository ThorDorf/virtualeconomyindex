namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>What narrows the page with every item of a game down.</summary>
/// <param name="CategoryPath">The first level of the path of a category, such as <c>knives</c>, or null for every kind.</param>
/// <param name="FromPrice">The lowest price that is shown, or null.</param>
/// <param name="BelowPrice">Prices from here on are left out, or null.</param>
/// <param name="Week">Whether only items are shown whose price went up, or down, in the past seven days.</param>
public sealed record AllItemsFilter(string? CategoryPath, decimal? FromPrice, decimal? BelowPrice, AllItemsWeek? Week)
{
    /// <summary>Every item.</summary>
    public static AllItemsFilter None { get; } = new(null, null, null, null);

    /// <summary>Whether any item is left out.</summary>
    public bool IsActive => this != None;
}
