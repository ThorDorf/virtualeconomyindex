using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>One filter of the item lists: its query parameter, its control and how its value reaches <see cref="IItemListQuery"/>.</summary>
public interface IItemListFilterDefinition
{
    /// <summary>The query parameter (decision URL-4).</summary>
    string ParameterName { get; }

    /// <summary>The position among the filters.</summary>
    int Order { get; }

    ItemListFilterControl Control { get; }

    /// <summary>What the filter chooses, for screen readers.</summary>
    string Label { get; }

    /// <summary>The choices that make sense for these items, in the order shown; empty for a price. The page leaves out what finds nothing.</summary>
    IReadOnlyList<ItemListFilterValue> ChoicesFor(IReadOnlyList<ItemListRowReadModel> rows);

    /// <summary>True when the filter is offered on the category path, for example <c>rifles/ak-47</c>.</summary>
    bool AppliesTo(string categoryPath);

    /// <summary>Writes the value into the filter; false when the value cannot be one.</summary>
    bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated);
}
