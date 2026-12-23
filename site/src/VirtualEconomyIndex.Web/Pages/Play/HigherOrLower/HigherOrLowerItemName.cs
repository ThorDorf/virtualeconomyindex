using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The name of an item as a large title and a small line: "Rust Coat" and "Nomad Knife, Well-Worn" for "★ Nomad Knife | Rust Coat".</summary>
/// <param name="Title">What the item is called.</param>
/// <param name="Kind">What it is and its variant, or empty.</param>
public sealed record HigherOrLowerItemName(string Title, string Kind)
{
    private const string NameBar = " | ";

    /// <summary>The category whose items have their own name first, such as "Ava | FBI".</summary>
    private const string CategoryWithNameFirst = "agents";

    /// <summary>The name in one line, for a screen reader.</summary>
    public string Full => Kind.Length == 0 ? Title : $"{Title}, {Kind}";

    public static HigherOrLowerItemName Of(HigherOrLowerItemReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return Of(item.ItemName, item.VariantLabel, item.CategoryPath);
    }

    public static HigherOrLowerItemName Of(string itemName, string variantLabel, string? categoryPath)
    {
        ArgumentNullException.ThrowIfNull(itemName);
        var parts = itemName.TrimStart('★', ' ').Split(NameBar).ToList();
        var titlePosition = parts.Count > 1 && categoryPath?.Split('/')[0] != CategoryWithNameFirst ? 1 : 0;
        var title = parts[titlePosition];
        parts.RemoveAt(titlePosition);
        if (VariantLabels.Shown(variantLabel) is { } label)
        {
            parts.Add(label);
        }

        return new HigherOrLowerItemName(title, string.Join(", ", parts));
    }
}
