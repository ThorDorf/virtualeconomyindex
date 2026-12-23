using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardPlace;

/// <summary>
/// The place of a drawn trading card among the cards of its set that the site follows, by price, with the next cards up and down.
/// Null for every other item and for a set with one card.
/// </summary>
public sealed class TradingCardPlaceSection(
    IItemListQuery itemListQuery,
    TradingCardFactory tradingCards,
    IStringLocalizer<TradingCardPlaceSection> text) : IPageSection<ItemPageContext>
{
    /// <summary>The cards shown: this one and two on each side, or more on one side at the top and the bottom of the set.</summary>
    private const int ShownCount = 5;

    /// <summary>More cards than any set has.</summary>
    private const int MaximumSetSize = 200;

    public int Order => 360;

    public string PartialPath => "~/Pages/Items/TradingCardPlace/_TradingCardPlace.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        var gamePath = "/" + item.Game.Slug + "/";
        if (item.Breadcrumb.Count < 3
            || item.Breadcrumb[^2] is not { Path: { } setPath, Name: var setName }
            || !setPath.StartsWith(gamePath, StringComparison.Ordinal)
            || tradingCards.Create(item.Game.Slug, item.Item.AttributesJson, [], itemName: item.Item.Name, imageSourceUrl: item.Item.ImageSourceUrl) is null)
        {
            return null;
        }

        var list = await itemListQuery.GetAsync(
            item.Game.Slug,
            setPath[gamePath.Length..].TrimEnd('/'),
            new ItemListFilter(null, null, null),
            ItemListSort.PriceDescending,
            new PagedRequest(1, MaximumSetSize),
            cancellationToken);
        var priced = (list?.Items ?? []).Where(candidate => candidate.ReferencePrice is not null).ToList();
        var index = priced.FindIndex(candidate => candidate.Slug == item.Item.Slug);
        if (index < 0 || priced.Count < 2)
        {
            return null;
        }

        var first = Math.Clamp(index - (ShownCount / 2), 0, Math.Max(0, priced.Count - ShownCount));
        var pockets = priced
            .Skip(first)
            .Take(ShownCount)
            .Select(candidate => (Item: candidate, Card: tradingCards.Create(
                item.Game.Slug,
                candidate.AttributesJson,
                candidate.Sparkline.Select(point => point.Value).ToList(),
                candidate.Slug == item.Item.Slug ? null : ItemPageBodyBuilder.ItemPath(item.Game.Slug, candidate.Slug),
                candidate.Name,
                candidate.ImageSourceUrl)))
            .Where(entry => entry.Card is not null)
            .Select(entry => new TradingCardPocket(entry.Card!, entry.Item.ReferencePrice!.Amount, entry.Item.ChangePercent30Days, entry.Card!.Url is null, entry.Card!.PictureName))
            .ToList();
        var heading = index == 0
            ? text.ForGame("HeadingFirst", item.Game.ShortName, setName)
            : text.ForGame("Heading", item.Game.ShortName, (index + 1).ToString(CultureInfo.InvariantCulture), setName);
        return new TradingCardPlaceModel(
            heading,
            text.ForGame("Lead", item.Game.ShortName, priced.Count.ToString(CultureInfo.InvariantCulture)),
            pockets,
            text.ForGame("AllCards", item.Game.ShortName, setName),
            setPath);
    }
}

/// <summary>The model of <c>_TradingCardPlace.cshtml</c>.</summary>
public sealed record TradingCardPlaceModel(string Heading, string Lead, IReadOnlyList<TradingCardPocket> Pockets, string SetLinkText, string SetPath);
