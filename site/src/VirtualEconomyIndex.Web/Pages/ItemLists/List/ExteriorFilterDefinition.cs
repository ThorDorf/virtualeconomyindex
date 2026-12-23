using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The <c>exterior</c> filter: the wear of a skin. The list then shows the price of every skin in that wear.</summary>
public sealed class ExteriorFilterDefinition(IOptions<ItemListOptions> options, IStringLocalizer<ItemListText> text) : IItemListFilterDefinition
{
    public string ParameterName => "exterior";

    public int Order => 15;

    public ItemListFilterControl Control => ItemListFilterControl.Chips;

    public string Label => text["ExteriorLabel"].Value;

    public IReadOnlyList<ItemListFilterValue> ChoicesFor(IReadOnlyList<ItemListRowReadModel> rows) =>
        options.Value.ExteriorSlugs.Select(slug => new ItemListFilterValue(slug, text["Exterior." + slug].Value)).ToList();

    public bool AppliesTo(string categoryPath) => true;

    public bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated)
    {
        ArgumentNullException.ThrowIfNull(filter);
        updated = filter with { VariantSlug = value };
        return options.Value.ExteriorSlugs.Contains(value, StringComparer.Ordinal);
    }
}
