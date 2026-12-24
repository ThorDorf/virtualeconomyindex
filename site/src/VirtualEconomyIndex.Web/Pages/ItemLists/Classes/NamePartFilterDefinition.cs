using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.Classes;

/// <summary>A filter on one part of the item names. The address holds the value as a slug: <c>?tournament=cologne-2014</c>.</summary>
public abstract class NamePartFilterDefinition(string listPath, IEnumerable<string> names, IStringLocalizer<ClassListText> text)
    : IItemListFilterDefinition
{
    private readonly List<KeyValuePair<string, string>> namesBySlug =
        names.Select((name, index) => KeyValuePair.Create(SlugGenerator.Generate(name, nameof(IItemListFilterDefinition), index).Value, name)).ToList();

    public abstract string ParameterName { get; }

    public abstract int Order { get; }

    public virtual ItemListFilterControl Control => ItemListFilterControl.Chips;

    public string Label => text["Label." + ParameterName].Value;

    public IReadOnlyList<ItemListFilterValue> ChoicesFor(IReadOnlyList<ItemListRowReadModel> rows) =>
        namesBySlug.ConvertAll(pair => new ItemListFilterValue(pair.Key, pair.Value));

    public bool AppliesTo(string categoryPath) => namesBySlug.Count > 0 && string.Equals(categoryPath, listPath, StringComparison.Ordinal);

    public bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var name = Find(value);
        updated = name is null ? filter : Apply(filter, name);
        return name is not null;
    }

    protected abstract ItemListFilter Apply(ItemListFilter filter, string name);

    private string? Find(string slug) => namesBySlug.Find(pair => string.Equals(pair.Key, slug, StringComparison.Ordinal)).Value;
}
