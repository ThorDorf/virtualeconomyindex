using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>"Index membership" (task WEB-022 step 3): the indexes that hold a variant of the item, with its weight.</summary>
public sealed class IndexMembershipSection(IDisplayFormatter formatter) : IPageSection<ItemPageContext>
{
    private const decimal PercentFactor = 100m;

    public int Order => 1000;

    public string PartialPath => "~/Pages/Items/Provenance/_IndexMembership.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var item = context.Item;
        var labels = item.Variants.ToDictionary(variant => variant.Identifier, variant => variant.Label);
        var rows = item.IndexMemberships
            .Select(membership => new IndexMembershipRow(
                membership.IndexName,
                membership.IsPageServed ? $"/indexes/{membership.IndexSlug}/" : null,
                labels.GetValueOrDefault(membership.VariantIdentifier),
                formatter.FormatSharePercent(membership.Weight * PercentFactor)))
            .ToList();

        return ValueTask.FromResult<object?>(rows.Count == 0 ? null : new IndexMembershipModel(item.Item.Name, rows));
    }
}

/// <summary>The model of <c>_IndexMembership.cshtml</c>.</summary>
public sealed record IndexMembershipModel(string ItemName, IReadOnlyList<IndexMembershipRow> Rows);

/// <summary>One index; <see cref="Path"/> is null when the index has no page yet.</summary>
public sealed record IndexMembershipRow(string Name, string? Path, string? VariantLabel, string WeightText);
