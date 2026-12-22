using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>One end of the price band: a non-negative amount in the currency of the page with a full stop as decimal separator.</summary>
public abstract class PriceFilterDefinition(IStringLocalizer<ItemListText> text, IDisplayFormatter formatter) : IItemListFilterDefinition
{
    public abstract string ParameterName { get; }

    public abstract int Order { get; }

    public ItemListFilterControl Control => ItemListFilterControl.PriceRange;

    public string Label => text[formatter.PricesAreConvertible ? LabelKey : LabelKey + ItemListText.InGameCurrencySuffix].Value;

    public IReadOnlyList<string> AllowedValues => [];

    protected abstract string LabelKey { get; }

    public string ValueLabel(string value) => value;

    public bool AppliesTo(string categoryPath) => true;

    public bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
        {
            updated = filter;
            return false;
        }

        updated = Apply(filter, amount);
        return true;
    }

    protected abstract ItemListFilter Apply(ItemListFilter filter, decimal amount);
}
