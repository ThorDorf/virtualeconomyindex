using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Variant;

/// <summary>
/// "Other variants" (playbook 3.3; product specification 3.5): every variant of the item with its reference price, 30 day
/// change, listings and liquidity score, the last two not for a game with its own exchange. The current variant and variants without a served page are plain text, the others link to their pages.
/// </summary>
public sealed class OtherVariantsSection(IDisplayFormatter formatter, IStringLocalizer<OtherVariantsSection> text) : IPageSection<ItemPageContext>
{
    public int Order => 750;

    public string PartialPath => "~/Pages/Items/Variant/_OtherVariants.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;

        // The item page has its own table of the wears of a skin. Versions of another kind, such as ranks, are listed here.
        if (!context.IsVariantPage && (item.Variants.Count < 2 || formatter.PricesAreConvertible))
        {
            return ValueTask.FromResult<object?>(null);
        }

        var rows = new List<OtherVariantRow>(item.Variants.Count);
        foreach (var variant in item.Variants)
        {
            var isCurrent = context.SelectedVariant is not null && variant.Identifier == context.SelectedVariant.Identifier;
            rows.Add(new OtherVariantRow(
                Label: variant.Label,
                IsCurrent: isCurrent,
                Path: isCurrent || !variant.IsPageServed ? null : ItemPageBodyBuilder.VariantPath(item.Game.Slug, item.Item.Slug, variant.Slug),
                ReferenceAmount: variant.ReferencePrice?.Amount,
                ObservedAt: variant.ReferencePrice is null ? null : new DateTimeOffset(DateTime.SpecifyKind(variant.ReferencePrice.ObservedAtUtc, DateTimeKind.Utc)),
                Source: variant.ReferencePrice?.MarketplaceName,
                ChangeText: formatter.FormatChangePercent(variant.ChangePercent30Days),
                ListingsText: formatter.FormatCount(variant.TotalQuantity, CountContext.Table),
                LiquidityText: variant.LiquidityScore is { } score ? formatter.FormatCount(score, CountContext.Table) : null));
        }

        ColumnDefinition[] columns =
        [
            new("variant", text.ForGame("ColumnVariant", item.Game.Slug)),
            new("price", text["ColumnPrice"].Value, Numeric: true),
            new("change", text["ColumnChange"].Value, Numeric: true),
            .. formatter.PricesAreConvertible
                ? (ColumnDefinition[])
                [
                    new("listings", text["ColumnListings"].Value, Numeric: true, Priority: 2),
                    new("liquidity", text["ColumnLiquidity"].Value, Numeric: true, Priority: 2),
                ]
                : [], // The exchange inside a game does not tell how many are for sale, and the score compares marketplaces.
        ];

        object model = new OtherVariantsModel(
            text.ForGame("Heading", item.Game.Slug),
            text["Caption", item.Item.Name].Value,
            columns,
            rows,
            formatter.MissingValueHtml());
        return ValueTask.FromResult<object?>(model);
    }
}

/// <summary>The model of <c>_OtherVariants.cshtml</c>.</summary>
public sealed record OtherVariantsModel(
    string Heading,
    string Caption,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<OtherVariantRow> Rows,
    IHtmlContent MissingValue);

/// <summary>One variant of the "Other variants" table; <see cref="Path"/> is null for the current variant and for one whose page is not served.</summary>
public sealed record OtherVariantRow(
    string Label,
    bool IsCurrent,
    string? Path,
    decimal? ReferenceAmount,
    DateTimeOffset? ObservedAt,
    string? Source,
    string ChangeText,
    string ListingsText,
    string? LiquidityText);
