using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.WarframeSet;

/// <summary>
/// Whether a Warframe set is cheaper whole or in parts (task EXP-035): the price of the set, the price of every part and their sum.
/// Shown on the page of the set and on the page of each part.
/// </summary>
public sealed class WarframeSetSection(IWarframeSetQuery query, IDisplayFormatter formatter, IStringLocalizer<WarframeSetSection> text) : IPageSection<ItemPageContext>
{
    private const string GameSlug = "warframe";

    public int Order => 720;

    public string PartialPath => "~/Pages/Items/WarframeSet/_WarframeSet.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.IsVariantPage
            || context.Item.Game.Slug != GameSlug
            || await query.GetAsync(context.Item.Item.Identifier, context.Item.Game.Identifier, cancellationToken) is not { } model)
        {
            return null;
        }

        var sum = model.Parts.All(part => part.Price is not null) ? model.Parts.Sum(part => part.Price * part.Quantity) : null;
        return new WarframeSetSectionModel(
            text["Heading"].Value,
            Compare(model.Set, sum),
            text["Caption", model.Set.Name].Value,
            [
                new ColumnDefinition("part", text["ColumnPart"].Value),
                new ColumnDefinition("quantity", text["ColumnQuantity"].Value, Numeric: true),
                new ColumnDefinition("price", text["ColumnPrice"].Value, Numeric: true),
            ],
            [
                .. model.Parts.Select(part => ToRow(part, context.Item.Item.Identifier)),
                ToRow(model.Set, context.Item.Item.Identifier),
            ]);
    }

    private string Compare(WarframeSetItemReadModel set, decimal? sum)
    {
        if (set.Price is not { } whole || sum is not { } parts)
        {
            return text["Incomplete"].Value;
        }

        var difference = parts - whole;
        var key = difference > 0m ? "SetIsCheaper" : difference < 0m ? "PartsAreCheaper" : "Same";
        return text[key, formatter.FormatPrice(whole), formatter.FormatPrice(parts), formatter.FormatPrice(Math.Abs(difference))].Value;
    }

    private WarframeSetRow ToRow(WarframeSetItemReadModel item, int shownItemIdentifier) => new(
        item.Name,
        item.Slug is null || item.ItemIdentifier == shownItemIdentifier ? null : ItemPageBodyBuilder.ItemPath(GameSlug, item.Slug),
        item.ItemIdentifier == shownItemIdentifier,
        formatter.FormatCount(item.Quantity, CountContext.Table),
        formatter.FormatPrice(item.Price));
}

/// <summary>The model of <c>_WarframeSet.cshtml</c>.</summary>
/// <param name="Heading">The heading of the section.</param>
/// <param name="Comparison">One sentence: which is cheaper and by how much.</param>
/// <param name="Caption">What the table lists.</param>
/// <param name="Columns">The columns of the table.</param>
/// <param name="Rows">The parts, then the set.</param>
public sealed record WarframeSetSectionModel(
    string Heading,
    string Comparison,
    string Caption,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<WarframeSetRow> Rows);

/// <summary>One line of the table; <see cref="Path"/> is null for the item of the page and for a page that is not served.</summary>
public sealed record WarframeSetRow(string Name, string? Path, bool IsCurrent, string QuantityText, string PriceText);
