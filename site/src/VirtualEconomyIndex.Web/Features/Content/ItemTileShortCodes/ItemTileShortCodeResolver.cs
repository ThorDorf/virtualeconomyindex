using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

namespace VirtualEconomyIndex.Web.Features.Content.ItemTileShortCodes;

/// <summary>
/// <c>{{items:most-expensive|cheapest:category:count}}</c>, <c>{{items:most-expensive-named:name:count}}</c> and
/// <c>{{items:pick:item:item}}</c>: items as large tiles with picture, price and graph. The rankings are those of the tables with
/// the same keys. An item without a page or a price is left out. Trading cards have no picture, so they are drawn as cards.
/// </summary>
public sealed class ItemTileShortCodeResolver(
    IPriceRankingQuery priceRankingQuery,
    IItemPageQuery itemPageQuery,
    IContainerPageQuery containerPageQuery,
    IPriceHistoryQuery priceHistoryQuery,
    IItemPictureColour pictureColour,
    TradingCardFactory tradingCards,
    IStringLocalizer<ItemTileShortCodesModule> text,
    IOptions<ItemTileShortCodeOptions> options,
    IOptions<TableShortCodeOptions> tableOptions,
    IOptions<ChartSeriesOptions> chartSeriesOptions,
    TimeProvider timeProvider) : IShortCodeResolver
{
    private const string PartialPath = "~/Pages/EditorialBlocks/Items/_ItemTileBlock.cshtml";
    private const string EveryCategory = "all";
    private const decimal PercentPerRatio = 100m;

    /// <summary>The slugs of the ordinary variant of an item, whose label says nothing to a reader.</summary>
    private static readonly string[] OrdinaryVariantSlugs = ["standard", "normal-quality"];

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "items", StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        if (invocation.Arguments.Count < 2)
        {
            return null;
        }

        var gameSlug = string.IsNullOrWhiteSpace(context.GameSlug) ? tableOptions.Value.GameSlug : context.GameSlug;
        var tiles = new List<ItemGraphTileContent>();
        var cards = new List<TradingCardPocket>();
        foreach (var reference in await FindItemsAsync(invocation.Arguments, gameSlug, cancellationToken))
        {
            if (await BuildTileAsync(gameSlug, reference, cancellationToken) is not { } built)
            {
                continue;
            }

            tiles.Add(built.Tile);
            if (tradingCards.Create(gameSlug, built.AttributesJson, built.Tile.DailyCloses ?? [], built.Tile.Url, built.Tile.Name, built.Tile.ImageKey) is { } card)
            {
                cards.Add(new TradingCardPocket(card, built.Tile.Price, built.Tile.ChangePercent, Label: card.PictureName));
            }
        }

        var note = tiles.Any(tile => tile.DailyCloses is not null)
            ? text["NoteWithGraph", chartSeriesOptions.Value.MaximumDays].Value
            : text["Note"].Value;
        return tiles.Count == 0 ? null : new BlockShortCodeResult(PartialPath, new ItemTileBlockViewModel(tiles, cards.Count == tiles.Count ? cards : [], note));
    }

    private async Task<IReadOnlyList<ItemReference>> FindItemsAsync(IReadOnlyList<string> arguments, string gameSlug, CancellationToken cancellationToken)
    {
        if (arguments[0] == "pick")
        {
            return [.. arguments
                .Skip(1)
                .Take(options.Value.MaximumTileCount)
                .Select(argument => ItemReference.TryParse(argument, out var reference) ? reference : null)
                .OfType<ItemReference>()];
        }

        PriceRankingDirection? direction = arguments[0] switch
        {
            "cheapest" => PriceRankingDirection.Cheapest,
            "most-expensive" or "most-expensive-named" => PriceRankingDirection.MostExpensive,
            _ => null,
        };
        if (direction is null
            || arguments.Count != 3
            || string.IsNullOrWhiteSpace(arguments[1])
            || !int.TryParse(arguments[2], NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            || count == 0)
        {
            return [];
        }

        var ranksByName = arguments[0] == "most-expensive-named";
        var ranking = await priceRankingQuery.GetAsync(
            new PriceRankingRequest(
                gameSlug,
                ranksByName || arguments[1] == EveryCategory ? null : arguments[1],
                direction.Value,
                tableOptions.Value.MinimumMarketplaceCount(gameSlug),
                Math.Min(count, options.Value.MaximumTileCount),
                ranksByName ? arguments[1] : null),
            cancellationToken);
        return [.. (ranking?.Rows ?? []).Select(row => new ItemReference(row.ItemSlug, row.VariantSlug))];
    }

    private async Task<(ItemGraphTileContent Tile, string? AttributesJson)?> BuildTileAsync(string gameSlug, ItemReference reference, CancellationToken cancellationToken)
    {
        var item = await itemPageQuery.GetAsync(gameSlug, reference.ItemSlug, cancellationToken);
        if (item is null
            || item.FindVariant(reference.VariantSlug) is not { ReferencePrice: { } price } variant
            || await FindPathAsync(item, cancellationToken) is not { } path)
        {
            return null;
        }

        var window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, chartSeriesOptions.Value.MaximumDays);
        var history = await priceHistoryQuery.GetAsync(
            variant.Identifier, marketplaceIdentifier: null, window.FromUtc, window.ToUtc, PriceHistoryGranularity.Daily, cancellationToken);
        var closes = (history?.Points ?? [])
            .Where(point => DateOnly.FromDateTime(point.PeriodStartUtc) >= window.FirstDay)
            .OrderBy(point => point.PeriodStartUtc)
            .Select(point => point.Close)
            .ToList();
        var hasGraph = closes.Count >= options.Value.MinimumGraphDays;

        // One variant of several is named when an author or a ranking chose it.
        var isNamed = reference.VariantSlug is not null && item.Variants.Count > 1 && !OrdinaryVariantSlugs.Contains(variant.Slug);
        var tile = new ItemGraphTileContent(
            isNamed ? text["ItemWithVariant", item.Item.Name, variant.Label].Value : item.Item.Name,
            path,
            item.Item.ImageSourceUrl,
            pictureColour.GetHueStep(item.Item.ImageSourceUrl, gameSlug),
            price.Amount,
            hasGraph && closes[0] != 0m ? (closes[^1] - closes[0]) / closes[0] * PercentPerRatio : null,
            hasGraph ? closes : null);
        return (tile, item.Item.AttributesJson);
    }

    /// <summary>The page of the item, or of the case, which has a page of its own kind; null when neither is served.</summary>
    private async Task<string?> FindPathAsync(ItemPageReadModel item, CancellationToken cancellationToken)
    {
        if (item.IndexState != IndexState.Hidden)
        {
            return $"/{item.Game.Slug}/items/{item.Item.Slug}/";
        }

        var container = await containerPageQuery.GetAsync(item.Game.Slug, item.Item.Slug, cancellationToken);
        return container is null || container.IndexState == IndexState.Hidden ? null : $"/{item.Game.Slug}/cases/{item.Item.Slug}/";
    }
}
