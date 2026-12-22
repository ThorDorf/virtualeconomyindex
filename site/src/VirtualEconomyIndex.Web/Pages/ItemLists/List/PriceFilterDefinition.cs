using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>One end of the price band: a non-negative amount in the currency of the page with a full stop as decimal separator.</summary>
public abstract class PriceFilterDefinition(IStringLocalizer<ItemListText> text, IDisplayFormatter formatter) : IItemListFilterDefinition
{
    /// <summary>Far above every price; a larger number is ignored, because the database cannot compare it.</summary>
    private const decimal HighestAmount = 1_000_000_000m;

    public abstract string ParameterName { get; }

    public abstract int Order { get; }

    public ItemListFilterControl Control => ItemListFilterControl.PriceRange;

    /// <summary>The label names the unit, so a game with several coins has its own (<c>PriceFromLabel.gwcopper</c>).</summary>
    public string Label => formatter.GameCurrencyCode is { } currency && text[LabelKey + "." + currency.ToLowerInvariant()] is { ResourceNotFound: false } ofCurrency
        ? ofCurrency.Value
        : text[formatter.PricesAreConvertible ? LabelKey : LabelKey + ItemListText.InGameCurrencySuffix].Value;

    public IReadOnlyList<string> AllowedValues => [];

    protected abstract string LabelKey { get; }

    public string ValueLabel(string value) => value;

    public bool AppliesTo(string categoryPath) => true;

    public bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (!decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) || amount > HighestAmount)
        {
            updated = filter;
            return false;
        }

        // Copper is how the prices are stored; nobody thinks of 250 gold as 2,500,000 copper.
        updated = Apply(filter, formatter.GameCurrencyCode == DisplayFormatter.CopperCode ? amount * DisplayFormatter.CopperPerGold : amount);
        return true;
    }

    protected abstract ItemListFilter Apply(ItemListFilter filter, decimal amount);
}
