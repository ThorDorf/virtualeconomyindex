using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.ShareCard;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ImportedHistory;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;
using VirtualEconomyIndex.Web.Pages.Play.ThisOrThat;
using VirtualEconomyIndex.Web.Pages.Play.TradeOffer;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>Fills a share card from the same read models as the page it belongs to, so both show the same figures.</summary>
public sealed class ShareCardFactory(
    IItemPageQuery itemPageQuery,
    IVariantPageQuery variantPageQuery,
    IContainerPageQuery containerPageQuery,
    IIndexPageQuery indexPageQuery,
    IGameListQuery gameListQuery,
    IOptions<HigherOrLowerOptions> higherOrLowerOptions,
    IOptions<ThisOrThatOptions> thisOrThatOptions,
    IOptions<OnePriceIsALieOptions> onePriceIsALieOptions,
    IOptions<TradeOfferOptions> tradeOfferOptions,
    IPriceHistoryQuery priceHistoryQuery,
    IndexChartDataFactory indexChartDataFactory,
    IndexPageBodyBuilder indexPageBodyBuilder,
    IItemPictureColour pictureColour,
    ShareCardPictureReader pictureReader,
    ImportedHistoryRules importedHistory,
    IDisplayFormatter formatter,
    IStringLocalizer<ShareCardFactory> text,
    TimeProvider timeProvider)
{
    private const int HistoryDays = 30;

    /// <summary>The blue of the index stages.</summary>
    private const int IndexHueStep = 8;

    /// <summary>A violet no other card has by default.</summary>
    private const int HigherOrLowerHueStep = 10;

    /// <summary>A warm red, so the cards of the games are told apart.</summary>
    private const int ThisOrThatHueStep = 1;

    /// <summary>A violet.</summary>
    private const int OnePriceIsALieHueStep = 10;

    /// <summary>A green.</summary>
    private const int TradeOfferHueStep = 5;

    /// <summary>The card of an item, or null when it has no served page or no price.</summary>
    public async Task<ShareCardModel?> ForItemAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
    {
        var page = await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden)
        {
            return null;
        }

        var variant = page.Variants.FirstOrDefault(candidate => candidate.Identifier == page.DefaultVariantIdentifier) ?? (page.Variants.Count > 0 ? page.Variants[0] : null);
        return variant?.ReferencePrice is not { } price
            ? null
            : await ForVariantAsync(page.Game.Slug, page.Item.Name, variant.Identifier, price.Amount, price.ObservedAtUtc, variant.ChangePercent30Days, variant.Label, page.Item.ImageSourceUrl, cancellationToken);
    }

    /// <summary>The card of one variant, or null when it has no served page or no price.</summary>
    public async Task<ShareCardModel?> ForVariantPageAsync(string gameSlug, string itemSlug, string variantSlug, CancellationToken cancellationToken)
    {
        var page = await variantPageQuery.GetAsync(gameSlug, itemSlug, variantSlug, cancellationToken);
        return page is null || page.IndexState == IndexState.Hidden || page.ReferencePrice is not { } price
            ? null
            : await ForVariantAsync(page.Game.Slug, page.Item.Name, page.Variant.Identifier, price.Amount, price.ObservedAtUtc, page.ChangePercent30Days, page.Variant.Label, page.Item.ImageSourceUrl, cancellationToken);
    }

    /// <summary>The card of a case, or null when it has no served page or no price.</summary>
    public async Task<ShareCardModel?> ForCaseAsync(string gameSlug, string containerSlug, CancellationToken cancellationToken)
    {
        var page = await containerPageQuery.GetAsync(gameSlug, containerSlug, cancellationToken);
        return page is null || page.IndexState == IndexState.Hidden || page.ReferencePrice is not { } price || page.DefaultVariant is not { } variant
            ? null
            : await ForVariantAsync(page.Game.Slug, page.Container.Name, variant.Identifier, price.Amount, price.ObservedAtUtc, variant.ChangePercent30Days, null, page.Container.ImageSourceUrl, cancellationToken);
    }

    /// <summary>The card of an index, or null when it has no served page or no value.</summary>
    public async Task<ShareCardModel?> ForIndexAsync(string indexSlug, CancellationToken cancellationToken)
    {
        var page = await indexPageQuery.GetAsync(indexSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden || page.Index.CurrentValue is not { } value)
        {
            return null;
        }

        var index = page.Index;
        var unit = indexPageBodyBuilder.UnitOf(index.Slug);
        var chart = await indexChartDataFactory.CreateAsync(index.Identifier, index.Slug, index.Name, ChartRange.ThirtyDays, unit, cancellationToken);
        return Create(
            index.Name,
            unit == ChartUnit.Currency ? formatter.FormatMarketValue(value) : formatter.FormatIndexValue(value),
            page.Statistics.ChangePercent30Days,
            chart.Points.Select(point => point.Value).ToList(),
            index.CurrentValueAtUtc ?? timeProvider.GetUtcNow().UtcDateTime,
            text["IndexNote"].Value,
            IndexHueStep);
    }

    /// <summary>The card of a finished daily round, or null when the game has no rounds or the result is not one of them. It has no day, so there are few different ones.</summary>
    public async Task<ShareCardModel?> ForHigherOrLowerAsync(string gameSlug, string result, CancellationToken cancellationToken)
    {
        var settings = higherOrLowerOptions.Value;
        if (!settings.Games.ContainsKey(gameSlug) || HigherOrLowerResult.TryRead(result, settings.QuestionCount) is not { } marks)
        {
            return null;
        }

        var game = (await gameListQuery.GetAsync(cancellationToken)).Games.FirstOrDefault(entry => entry.Slug == gameSlug);
        return new ShareCardModel(
            text["HigherOrLowerTitle"].Value,
            text["HigherOrLowerScore", marks.Count(mark => mark), marks.Count].Value,
            null,
            null,
            string.Empty,
            [],
            game?.Name ?? gameSlug,
            text["HigherOrLowerNote"].Value,
            HigherOrLowerHueStep,
            marks);
    }

    /// <summary>The card of a finished round of "This or that", or null when the result is not one of them.</summary>
    public ShareCardModel? ForThisOrThat(string result) =>
        HigherOrLowerResult.TryRead(result, thisOrThatOptions.Value.QuestionCount) is not { } marks
            ? null
            : new ShareCardModel(
                text["ThisOrThatTitle"].Value,
                text["HigherOrLowerScore", marks.Count(mark => mark), marks.Count].Value,
                null,
                null,
                string.Empty,
                [],
                text["ThisOrThatGames"].Value,
                text["HigherOrLowerNote"].Value,
                ThisOrThatHueStep,
                marks);

    /// <summary>The card of a finished round of "One price is a lie", or null when the result is not one of them.</summary>
    public ShareCardModel? ForOnePriceIsALie(string result) =>
        HigherOrLowerResult.TryRead(result, onePriceIsALieOptions.Value.QuestionCount) is not { } marks
            ? null
            : new ShareCardModel(
                text["OnePriceIsALieTitle"].Value,
                text["HigherOrLowerScore", marks.Count(mark => mark), marks.Count].Value,
                null,
                null,
                string.Empty,
                [],
                text["OnePriceIsALieGames"].Value,
                text["HigherOrLowerNote"].Value,
                OnePriceIsALieHueStep,
                marks);

    /// <summary>The card of a finished round of "Trade offer", or null when the result is not one of them.</summary>
    public ShareCardModel? ForTradeOffer(string result) =>
        HigherOrLowerResult.TryRead(result, tradeOfferOptions.Value.QuestionCount) is not { } marks
            ? null
            : new ShareCardModel(
                text["TradeOfferTitle"].Value,
                text["HigherOrLowerScore", marks.Count(mark => mark), marks.Count].Value,
                null,
                null,
                string.Empty,
                [],
                text["ThisOrThatGames"].Value,
                text["HigherOrLowerNote"].Value,
                TradeOfferHueStep,
                marks);

    /// <summary>The panels of the card of a page, or null when none of the pictures can be read.</summary>
    public async Task<IReadOnlyList<ShareCardPanel>?> ForPageAsync(PageShareCard card, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(card);
        var panels = new List<ShareCardPanel>(card.TileCount);

        // As many at once as are shown, because the one who asks waits a few seconds at most; the spare ones only when a picture is missing.
        foreach (var tiles in card.Tiles.Chunk(card.TileCount))
        {
            var pictures = await Task.WhenAll(tiles.Select(tile => pictureReader.ReadAsync(tile.ImageKey, cancellationToken)));
            foreach (var (tile, picture) in tiles.Zip(pictures))
            {
                if (picture is null || panels.Count == card.TileCount)
                {
                    continue;
                }

                var hue = pictureColour.GetHueStep(tile.ImageKey) ?? 0;
                panels.Add(new ShareCardPanel(picture, tile.Caption, tile.HasRisen, panels.Count == 0 ? hue : ApartFrom(panels[^1].HueStep, hue)));
            }

            if (panels.Count == card.TileCount)
            {
                break;
            }
        }

        return panels.Count == 0 ? null : panels;
    }

    /// <summary>The hue moved on until two panels side by side never look alike.</summary>
    private static int ApartFrom(int neighbour, int hue)
    {
        const int SmallestDistance = 2;
        var distance = (hue - neighbour + ItemTintColour.HueCount) % ItemTintColour.HueCount;
        return distance < SmallestDistance ? (neighbour + SmallestDistance) % ItemTintColour.HueCount
            : distance > ItemTintColour.HueCount - SmallestDistance ? (neighbour - SmallestDistance + ItemTintColour.HueCount) % ItemTintColour.HueCount
            : hue;
    }

    private async Task<ShareCardModel> ForVariantAsync(
        string gameSlug,
        string name,
        int variantIdentifier,
        decimal price,
        DateTime observedAtUtc,
        decimal? changePercent,
        string? label,
        string? imageSourceUrl,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var history = await priceHistoryQuery.GetAsync(variantIdentifier, null, now.Date.AddDays(-HistoryDays), now, PriceHistoryGranularity.Daily, cancellationToken);
        var card = Create(
            name,
            formatter.FormatPrice(price),
            changePercent,
            importedHistory.Shareable(gameSlug, history?.Points).Select(point => point.Close).ToList(),
            observedAtUtc,
            string.IsNullOrWhiteSpace(label) ? text["PriceNote"].Value : text["PriceNoteWithLabel", label].Value,
            pictureColour.GetHueStep(imageSourceUrl));
        return card with { Picture = await pictureReader.ReadAsync(imageSourceUrl, cancellationToken) };
    }

    private ShareCardModel Create(
        string title,
        string valueText,
        decimal? changePercent,
        IReadOnlyList<decimal> closes,
        DateTime valueAtUtc,
        string sourceNote,
        int? hueStep) => new(
            title,
            valueText,
            changePercent is null ? null : formatter.FormatChangePercent(changePercent),
            changePercent,
            text["ChangeWindow"].Value,
            closes,
            formatter.FormatDate(new DateTimeOffset(DateTime.SpecifyKind(valueAtUtc, DateTimeKind.Utc))),
            sourceNote,
            hueStep);
}
