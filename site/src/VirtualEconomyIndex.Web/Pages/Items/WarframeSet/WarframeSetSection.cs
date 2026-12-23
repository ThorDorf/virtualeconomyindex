using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.WarframeSet;

/// <summary>
/// Whether a Warframe set is cheaper whole or in parts (task EXP-035): the price of the set, the price of every part and their sum.
/// Shown on the page of the set and on the page of each part, directly below its opening. When every part has a price, a ring
/// divides their sum among them and the visitor ticks the parts they own; otherwise a table lists the prices there are.
/// </summary>
public sealed class WarframeSetSection(IWarframeSetQuery query, IDisplayFormatter formatter, IItemPictureColour pictureColour, IStringLocalizer<WarframeSetSection> text) : IPageSection<ItemPageContext>
{
    private const string GameSlug = "warframe";

    private const string SetSuffix = " Set";

    /// <summary>The empty space between two pieces of the ring, in percent of the ring.</summary>
    private const decimal Gap = 1m;

    /// <summary>A part that costs next to nothing still has a visible piece.</summary>
    private const decimal SmallestPiece = 1m;

    public int Order => 310;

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
            sum > 0m ? BuildRing(model, sum.Value, ItemTintColour.AttributeValue(pictureColour.GetHueStep(context.Item.Item.ImageSourceUrl, GameSlug)), context.Item.Item.Identifier) : null,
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

    /// <summary>The parts from the most to the least expensive, each with its share of the ring.</summary>
    private WarframeSetRing BuildRing(WarframeSetReadModel model, decimal sum, string tint, int shownItemIdentifier)
    {
        var parts = model.Parts
            .Select(part => (Name: ShortName(part.Name, model.Set.Name), Path: PathOf(part, shownItemIdentifier), part.Quantity, Amount: part.Price!.Value * part.Quantity))
            .OrderByDescending(part => part.Amount)
            .ToList();
        var pieces = new List<WarframeSetPiece>();
        var available = 100m - (parts.Count * (Gap + SmallestPiece));
        var start = 0m;
        foreach (var (name, path, quantity, amount) in parts)
        {
            var length = SmallestPiece + (available * amount / sum);
            pieces.Add(new WarframeSetPiece(
                quantity > 1 ? text["PieceName", name, quantity.ToString(CultureInfo.InvariantCulture)].Value : name,
                path,
                formatter.FormatPrice(amount),
                Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture),
                string.Create(CultureInfo.InvariantCulture, $"{length:0.##} {100m - length:0.##}"),
                string.Create(CultureInfo.InvariantCulture, $"{-start:0.##}")));
            start += length + Gap;
        }

        // The words of the script: {0} is the difference, which it counts itself.
        var unit = text["Unit"].Value;
        return new WarframeSetRing(
            tint,
            pieces,
            Math.Round(sum, 0, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture),
            unit,
            ToRow(model.Set, shownItemIdentifier),
            model.Set.Price is { } whole ? Math.Round(whole, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture) : null,
            text["PartsStillCheaper", "{0}"].Value,
            text["SetNowCheaper", "{0}"].Value,
            text["SameNow"].Value,
            text["Complete"].Value);
    }

    /// <summary>"Chassis Blueprint" for "Akjagara Prime Chassis Blueprint" of the "Akjagara Prime Set".</summary>
    private static string ShortName(string partName, string setName)
    {
        var shared = setName.EndsWith(SetSuffix, StringComparison.Ordinal) ? setName[..^SetSuffix.Length] + " " : null;
        return shared is not null && partName.Length > shared.Length && partName.StartsWith(shared, StringComparison.Ordinal)
            ? partName[shared.Length..]
            : partName;
    }

    private string Compare(WarframeSetItemReadModel set, decimal? sum)
    {
        if (set.Price is not { } whole || sum is not { } parts)
        {
            return text["Incomplete"].Value;
        }

        var difference = parts - whole;
        var key = difference > 0m ? "SetIsCheaper" : difference < 0m ? "PartsAreCheaper" : "Same";
        return text[key, formatter.FormatPrice(Math.Abs(difference))].Value;
    }

    private static string? PathOf(WarframeSetItemReadModel item, int shownItemIdentifier) =>
        item.Slug is null || item.ItemIdentifier == shownItemIdentifier ? null : ItemPageBodyBuilder.ItemPath(GameSlug, item.Slug);

    private WarframeSetRow ToRow(WarframeSetItemReadModel item, int shownItemIdentifier) => new(
        item.Name,
        PathOf(item, shownItemIdentifier),
        item.ItemIdentifier == shownItemIdentifier,
        formatter.FormatCount(item.Quantity, CountContext.Table),
        formatter.FormatPrice(item.Price));
}

/// <summary>The model of <c>_WarframeSet.cshtml</c>.</summary>
/// <param name="Heading">The heading of the ring or the table.</param>
/// <param name="Comparison">One sentence: which is cheaper and by how much.</param>
/// <param name="Ring">The ring of parts, or null when a part has no price.</param>
/// <param name="Caption">What the table lists.</param>
/// <param name="Columns">The columns of the table.</param>
/// <param name="Rows">The parts, then the set.</param>
public sealed record WarframeSetSectionModel(
    string Heading,
    string Comparison,
    WarframeSetRing? Ring,
    string Caption,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<WarframeSetRow> Rows);

/// <summary>The ring of parts and the sentences its script chooses from once a part is ticked.</summary>
/// <param name="Tint">The colour of the item, as on its opening.</param>
/// <param name="Pieces">The parts from the most to the least expensive.</param>
/// <param name="TotalText">The price of all parts, without the unit.</param>
/// <param name="Unit">The unit of the prices.</param>
/// <param name="WholeSet">The set itself, the last line below the parts.</param>
/// <param name="SetPrice">The price of the whole set for the script, or null when it is unknown.</param>
/// <param name="PartsAreCheaper">The missing parts cost less than the set; {0} is the difference.</param>
/// <param name="SetIsCheaper">The missing parts cost more than the set; {0} is the difference.</param>
/// <param name="Same">The missing parts cost what the set costs.</param>
/// <param name="Complete">Every part is ticked.</param>
public sealed record WarframeSetRing(
    string Tint,
    IReadOnlyList<WarframeSetPiece> Pieces,
    string TotalText,
    string Unit,
    WarframeSetRow WholeSet,
    string? SetPrice,
    string PartsAreCheaper,
    string SetIsCheaper,
    string Same,
    string Complete);

/// <summary>One piece of the ring; <see cref="Path"/> is null for the item of the page and for a page that is not served. The dashes are those of a circle whose circumference counts as 100.</summary>
public sealed record WarframeSetPiece(string Name, string? Path, string PriceText, string Amount, string Dashes, string DashOffset);

/// <summary>One line of the table; <see cref="Path"/> is null for the item of the page and for a page that is not served.</summary>
public sealed record WarframeSetRow(string Name, string? Path, bool IsCurrent, string QuantityText, string PriceText);
