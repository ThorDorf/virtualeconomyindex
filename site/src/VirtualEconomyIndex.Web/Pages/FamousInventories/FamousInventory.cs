namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>The inventory of a person at the prices of now.</summary>
/// <param name="Person">Whose it is.</param>
/// <param name="ReadAtUtc">When Steam was last asked what is in it.</param>
/// <param name="Items">The items with a price, the most valuable first.</param>
/// <param name="DayChange">What the prices of the last 24 hours did to it, in United States dollars; null when too few items have a known change.</param>
public sealed record FamousInventory(FamousPerson Person, DateTime ReadAtUtc, IReadOnlyList<FamousItem> Items, decimal? DayChange)
{
    public decimal Value { get; } = Items.Sum(item => item.Value);

    public int PieceCount { get; } = Items.Sum(item => item.Quantity);

    /// <summary>The item that stands for the person: the dearest skin, or the dearest of all when there is none.</summary>
    public FamousItem Face { get; } = Items.Where(item => item.IsSkin).MaxBy(item => item.Price) ?? Items[0];

    /// <summary>The change of the day in percent of what it was worth before.</summary>
    public decimal? DayChangePercent => DayChange is { } change && Value - change > 0m ? change / (Value - change) * 100m : null;

    public string Path => FamousInventoriesPaths.Of(Person.Slug);

    public static FamousInventory Create(FamousPerson person, DateTime readAtUtc, IEnumerable<FamousItem> items, FamousInventoriesOptions options)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(options);

        var sorted = items
            .Select(item => Math.Abs(item.DayChangePercent ?? 0m) > options.MaximumDayChangePercent ? item with { DayChangePercent = null } : item)
            .OrderByDescending(item => item.Value)
            .ThenBy(item => item.Title, StringComparer.Ordinal)
            .ToList();
        var known = sorted.Where(item => item.DayChangePercent is not null).ToList();
        var isKnown = known.Sum(item => item.Value) >= sorted.Sum(item => item.Value) * options.MinimumKnownPercent / 100m;
        return new FamousInventory(person, readAtUtc, sorted, isKnown && known.Count > 0 ? known.Sum(item => item.DayChange) : null);
    }
}

/// <summary>One kind of item in the inventory, with all pieces of it.</summary>
/// <param name="VariantIdentifier">The variant in the catalogue.</param>
/// <param name="Title">What it is called, such as "Dragon Lore".</param>
/// <param name="Kind">What it is, such as "AWP, Field-Tested".</param>
/// <param name="ImageKey">The key of its picture, or null.</param>
/// <param name="PagePath">The address of its page, or null.</param>
/// <param name="Quantity">How many pieces there are.</param>
/// <param name="Price">The price of one now.</param>
/// <param name="DayChangePercent">Its change over 24 hours, or null while it is not known.</param>
/// <param name="IsSkin">Whether it is a weapon, a knife or gloves, not a sticker or a case.</param>
/// <param name="IsVersion">Whether the price is that of a version, such as a ruby, that the price history does not know.</param>
public sealed record FamousItem(
    int VariantIdentifier,
    string Title,
    string Kind,
    string? ImageKey,
    string? PagePath,
    int Quantity,
    decimal Price,
    decimal? DayChangePercent,
    bool IsSkin,
    bool IsVersion)
{
    public decimal Value => Price * Quantity;

    /// <summary>What the day did to all pieces, in United States dollars.</summary>
    public decimal DayChange => DayChangePercent is { } percent && percent > -100m ? Value - Value / (1m + percent / 100m) : 0m;
}
