using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>One end of the price band: a non-negative amount in the currency of the page with a full stop as decimal separator.</summary>
public abstract class PriceFilterDefinition(IStringLocalizer<ItemListText> text, IDisplayFormatter formatter) : IItemListFilterDefinition
{
    /// <summary>Far above every price; a larger number is ignored, because the database cannot compare it.</summary>
    private const decimal HighestAmount = 100_000_000_000m;

    public abstract string ParameterName { get; }

    public abstract int Order { get; }

    public ItemListFilterControl Control => ItemListFilterControl.PriceRange;

    public string Label => text[LabelKey].Value;

    protected abstract string LabelKey { get; }

    /// <summary>
    /// How many stored units one unit of the address is. Copper is how the prices of Guild Wars 2 are stored; nobody thinks of
    /// 250 gold as 2,500,000 copper.
    /// </summary>
    public static decimal UnitOf(IDisplayFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        return formatter.GameCurrencyCode == DisplayFormatter.CopperCode ? DisplayFormatter.CopperPerGold : 1m;
    }

    public IReadOnlyList<ItemListFilterValue> ChoicesFor(IReadOnlyList<ItemListRowReadModel> rows) => [];

    public bool AppliesTo(string categoryPath) => true;

    public bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) || amount > HighestAmount)
        {
            updated = filter;
            return false;
        }

        updated = Apply(filter, amount * UnitOf(formatter));
        return true;
    }

    protected abstract ItemListFilter Apply(ItemListFilter filter, decimal amount);
}
