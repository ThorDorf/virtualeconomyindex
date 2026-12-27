using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.LiveExchange;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;
using VirtualEconomyIndex.Web.Pages.Play.ThisOrThat;
using VirtualEconomyIndex.Web.Pages.Play.TradeOffer;

namespace VirtualEconomyIndex.Web.Pages.Play.Overview;

/// <summary>The games to play, each with its first question of today. A game without a round is left out.</summary>
public sealed class PlayTiles(
    TradeOfferRounds tradeOfferRounds,
    ITradeOfferRoundStore tradeOfferStore,
    HigherOrLowerRoundReader higherOrLowerRounds,
    ThisOrThatRounds thisOrThatRounds,
    IThisOrThatRoundStore thisOrThatStore,
    OnePriceIsALieRounds onePriceIsALieRounds,
    IOnePriceIsALieRoundStore onePriceIsALieStore,
    LiveExchangeFeed liveExchangeFeed,
    IItemPictureColour pictureColour,
    IItemPictureEdges pictureEdges,
    IOptions<HigherOrLowerOptions> higherOrLowerOptions,
    IOptions<LiveExchangeOptions> liveExchangeOptions)
{
    private const int PictureSize = 512;

    /// <summary>Two steps are 60 degrees: two sides never look alike.</summary>
    private const int SmallestHueDistance = 2;

    public async Task<IReadOnlyList<PlayTile>> GetAsync(CancellationToken cancellationToken)
    {
        var tiles = new List<PlayTile>();
        if (await tradeOfferRounds.GetDailyAsync(cancellationToken) is { } tradeOffer
            && await tradeOfferStore.GetAsync(tradeOffer, cancellationToken) is [var offer, ..])
        {
            tiles.Add(CreateTile("TradeOffer", TradeOfferModel.PagePath, [.. new[] { offer.Given, offer.Received }.Select(side => side.Items.Select(entry => entry.Item.ImageSourceUrl))]));
        }

        if (await higherOrLowerRounds.ReadAsync(higherOrLowerOptions.Value.GameSlug, null, null, cancellationToken) is { Items: [var known, var asked, ..] })
        {
            tiles.Add(CreateTile("HigherOrLower", HigherOrLowerPaths.Default, [[known.ImageSourceUrl], [asked.ImageSourceUrl]]));
        }

        if (await thisOrThatRounds.GetDailyAsync(cancellationToken) is { } thisOrThat
            && await thisOrThatStore.GetAsync(thisOrThat, cancellationToken) is [var pair, ..])
        {
            tiles.Add(CreateTile("ThisOrThat", ThisOrThatModel.PagePath, [[pair.First.Item.ImageSourceUrl], [pair.Second.Item.ImageSourceUrl]]));
        }

        if (await onePriceIsALieRounds.GetDailyAsync(cancellationToken) is { } onePriceIsALie
            && await onePriceIsALieStore.GetAsync(onePriceIsALie, cancellationToken) is [var choices, ..])
        {
            tiles.Add(CreateTile("OnePriceIsALie", OnePriceIsALieModel.PagePath, [.. choices.Select(choice => new[] { choice.Item.ImageSourceUrl })]));
        }

        if (await liveExchangeFeed.GetAsync(cancellationToken) is { Sales.Count: > 0 } snapshot)
        {
            var dearest = snapshot.Sales.OrderByDescending(sale => sale.Price).Take(3).Select(sale => CreatePicture(sale.ImageSourceUrl));
            tiles.Add(new PlayTile("LiveExchange", LiveExchangePaths.Of(liveExchangeOptions.Value.GameSlug), [new PlayTileSide(liveExchangeOptions.Value.Tint, [.. dearest])]));
        }

        return tiles;
    }

    private PlayTile CreateTile(string key, string path, IReadOnlyList<IEnumerable<string?>> sides)
    {
        var hues = new List<int>(sides.Count);
        var created = new List<PlayTileSide>(sides.Count);
        foreach (var side in sides)
        {
            var pictures = side.ToList();
            var own = pictureColour.GetHueStep(pictures[0]) ?? 0;
            var hue = Enumerable.Range(0, ItemTintColour.HueCount)
                .Select(step => (own + step) % ItemTintColour.HueCount)
                .FirstOrDefault(candidate => hues.TrueForAll(other => Distance(candidate, other) >= SmallestHueDistance), own);
            hues.Add(hue);
            created.Add(new PlayTileSide(hue, [.. pictures.Select(CreatePicture)]));
        }

        return new PlayTile(key, path, created);
    }

    private HigherOrLowerPicture CreatePicture(string? imageKey) => new(imageKey, pictureEdges.GetBox(imageKey).ToViewBox(PictureSize), PictureSize);

    private static int Distance(int hue, int other)
    {
        var steps = Math.Abs(hue - other);
        return Math.Min(steps, ItemTintColour.HueCount - steps);
    }
}
