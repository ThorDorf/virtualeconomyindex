using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The <c>rarity</c> filter.</summary>
public sealed class RarityFilterDefinition(IOptions<ItemListOptions> options, IStringLocalizer<ItemListText> text) : IItemListFilterDefinition
{
    public string ParameterName => "rarity";

    public int Order => 10;

    public ItemListFilterControl Control => ItemListFilterControl.Select;

    public string Label => text["RarityLabel"].Value;

    public IReadOnlyList<string> AllowedValues => options.Value.RarityKeys.ToList();

    public string ValueLabel(string value)
    {
        var label = text["Rarity." + value];
        return label.ResourceNotFound ? value : label.Value;
    }

    public bool AppliesTo(string categoryPath)
    {
        ArgumentNullException.ThrowIfNull(categoryPath);
        var topCategory = categoryPath.Split('/')[0];
        return !options.Value.CategoriesWithoutRarityFilter.Contains(topCategory, StringComparer.Ordinal);
    }

    public bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var allowed = options.Value.RarityKeys.Contains(value, StringComparer.Ordinal);
        updated = allowed ? filter with { RarityKey = value } : filter;
        return allowed;
    }
}
