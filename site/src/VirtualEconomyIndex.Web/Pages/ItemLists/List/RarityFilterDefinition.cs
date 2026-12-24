using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The <c>rarity</c> filter: the rarities the items of the list have, lowest first. A list with one rarity or none does not show it.</summary>
public sealed class RarityFilterDefinition(IStringLocalizer<ItemListText> text) : IItemListFilterDefinition
{
    /// <summary>The longest value the catalogue can hold; anything longer is not a rarity.</summary>
    private const int MaximumLength = 100;

    public string ParameterName => "rarity";

    public int Order => 10;

    public ItemListFilterControl Control => ItemListFilterControl.Chips;

    public string Label => text["RarityLabel"].Value;

    public IReadOnlyList<ItemListFilterValue> ChoicesFor(IReadOnlyList<ItemListRowReadModel> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        // The printed rarities of a trading card have no order of their own, so the ones most cards have stand first.
        // A name with an underscore is a key the source has no name for.
        return rows
            .Where(row => row.Rarity is { } rarity && !rarity.Name.Contains('_', StringComparison.Ordinal))
            .GroupBy(row => row.Rarity!.Key, StringComparer.Ordinal)
            .OrderBy(rarity => rarity.First().Rarity!.SortOrder)
            .ThenByDescending(rarity => rarity.Count())
            .ThenBy(rarity => rarity.Key, StringComparer.Ordinal)
            .Select(rarity => new ItemListFilterValue(rarity.Key, LabelOf(rarity.First().Rarity!), rarity.First().Rarity!.ColourHex))
            .ToList();
    }

    public bool AppliesTo(string categoryPath) => true;

    public bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(filter);
        updated = filter with { RarityKey = value };
        return value.Length <= MaximumLength;
    }

    private string LabelOf(ItemListRarityReadModel rarity)
    {
        var label = text["Rarity." + rarity.Key];
        return label.ResourceNotFound ? rarity.Name : label.Value;
    }
}
