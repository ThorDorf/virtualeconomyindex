using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>One filter of the item lists: its query parameter, its control and how its value reaches <see cref="IItemListQuery"/>.</summary>
public interface IItemListFilterDefinition
{
    /// <summary>The query parameter (decision URL-4).</summary>
    string ParameterName { get; }

    /// <summary>The position in the filter form.</summary>
    int Order { get; }

    ItemListFilterControl Control { get; }

    /// <summary>The label of the control.</summary>
    string Label { get; }

    /// <summary>The values of a <see cref="ItemListFilterControl.Select"/> or checkbox; empty for a price.</summary>
    IReadOnlyList<string> AllowedValues { get; }

    /// <summary>The text of one allowed value.</summary>
    string ValueLabel(string value);

    /// <summary>True when the filter is offered on the category path, for example <c>rifles/ak-47</c>.</summary>
    bool AppliesTo(string categoryPath);

    /// <summary>Writes the value into the filter; false when the value is outside the allowed set.</summary>
    bool TryApply(string value, ItemListFilter filter, out ItemListFilter updated);
}
