using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Related;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Worth;

/// <summary>
/// "One Abyssal whip is worth 973 sharks": what the same money buys, as a whole number of another real item. Games priced in dollars
/// are compared with each other, so the visitor meets another game; a game with a currency of its own with itself.
/// </summary>
public sealed class ItemWorthSection(
    KnownItems knownItems,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IStringLocalizer<ItemWorthSection> text,
    IOptions<ItemWorthOptions> options) : IPageSection<ItemPageContext>
{
    public int Order => 554;

    public string PartialPath => "~/Pages/Items/Worth/_ItemWorth.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (context.SelectedVariant?.ReferencePrice?.Amount is not (> 0m and var price) || options.Value.GamesLeftOut.Contains(item.Game.Slug, StringComparer.Ordinal))
        {
            return ValueTask.FromResult<object?>(null);
        }

        var isInDollars = formatter.PricesAreConvertible;
        var beside = item.RelatedItems.Select(related => ItemPageBodyBuilder.ItemPath(item.Game.Slug, related.Slug)).Append(ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug)).ToHashSet(StringComparer.Ordinal);
        var matches = knownItems.For(item.Game.Slug, isInDollars)
            .Where(known => isInDollars ? known.GameSlug != item.Game.Slug : !beside.Contains(known.Path))
            .Select((known, rank) => (Item: known, Rank: rank, Pieces: Pieces(price, known.Price)))
            .Where(match => match.Pieces is not null)
            // Several of a cheaper item before a part of a dearer one, a small number before a large one, then the best known.
            .OrderBy(match => match.Pieces < 0)
            .ThenBy(match => Math.Abs(match.Pieces!.Value) > options.Value.EasyPieceCount)
            .ThenBy(match => match.Rank)
            .DistinctBy(match => match.Item.Name)
            .ToList();

        // One from each game first; a second of the same game only when there are too few games.
        var shown = matches
            .GroupBy(match => match.Item.GameSlug)
            .SelectMany(game => game.Select((match, place) => (Match: match, Place: place)))
            .OrderBy(candidate => candidate.Place)
            .Take(options.Value.ShownCount)
            .Select(candidate => new ItemWorthMatch(
                candidate.Match.Pieces is < 0 and var parts ? "1/" + formatter.FormatCount(-parts, CountContext.Table) : formatter.FormatCount(candidate.Match.Pieces!.Value, CountContext.Table),
                candidate.Match.Item.Name,
                isInDollars ? candidate.Match.Item.GameName : text["Each", formatter.FormatPrice(candidate.Match.Item.Price)].Value,
                candidate.Match.Item.Path,
                ItemDrawing.RealPicture(candidate.Match.Item.ImageKey),
                ItemTintColour.AttributeValue(pictureColour.GetHueStep(candidate.Match.Item.ImageKey, candidate.Match.Item.GameSlug))))
            .ToList();
        return ValueTask.FromResult<object?>(shown.Count == 0 ? null : new ItemWorthModel(text["Heading", KnownItemName.Of(item.Item.Name)].Value, shown));
    }

    /// <summary>How many of the other item the price buys, negative for the parts of one that it buys, or null when no whole number comes close.</summary>
    private int? Pieces(decimal price, decimal other)
    {
        var buysSeveral = price >= other;
        var ratio = buysSeveral ? price / other : other / price;
        if (ratio > (buysSeveral ? options.Value.MaximumPieceCount : options.Value.EasyPieceCount))
        {
            return null;
        }

        var pieces = Math.Round(ratio, MidpointRounding.AwayFromZero);
        return Math.Abs(pieces / ratio - 1m) * 100m > options.Value.MaximumDifferencePercent ? null : (int)(buysSeveral ? pieces : -pieces);
    }
}

/// <summary>The model of <c>_ItemWorth.cshtml</c>.</summary>
public sealed record ItemWorthModel(string Heading, IReadOnlyList<ItemWorthMatch> Matches);

/// <summary>One comparison: "3", "Dragonclaw Hook", "Dota 2".</summary>
public sealed record ItemWorthMatch(string CountText, string Name, string Note, string Url, string? ImageKey, string Tint);
