using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.ChartShortCodes;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ItemTileShortCodes;
using VirtualEconomyIndex.Web.Features.Content.Markdown;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

/// <summary>Implementation of <see cref="IEditorialShowcaseBuilder"/>. The line of an item is the one the chart code draws in a text.</summary>
public sealed class EditorialShowcaseBuilder(
    IContentDocumentService contentDocuments,
    IItemPageQuery itemPageQuery,
    IContainerPageQuery containerPageQuery,
    ITextItemsQuery textItemsQuery,
    IEnumerable<IShortCodeResolver> shortCodeResolvers,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IOptions<EditorialShowcaseOptions> options,
    IStringLocalizer<EditorialShowcaseModule> text) : IEditorialShowcaseBuilder
{
    private const string Cs2GameSlug = "cs2";
    private const string ItemChartRange = "90-days";
    private const int ItemChartDays = 90;

    public async Task<EditorialShowcase> BuildAsync(ContentDocument document, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);

        PageCurrency.UseGameOfText(GameSlug(document.FrontMatter));
        foreach (var itemSlug in ItemsToShow(document.FrontMatter))
        {
            if (await itemPageQuery.GetAsync(GameSlug(document.FrontMatter), itemSlug, cancellationToken) is { } item)
            {
                return await BuildItemShowcaseAsync(document, item, cancellationToken);
            }
        }

        var chart = document.Body.Segments.OfType<PartialContentSegment>().Select(segment => segment.Model).OfType<ChartBlockViewModel>().FirstOrDefault();
        var showcase = chart is null ? EditorialShowcase.Empty : BuildChartShowcase(chart.Select(rangeValue: null));
        var picture = FindPicture(document.FrontMatter, document.UrlPath);
        return showcase with { ImageKey = picture.ImageKey, Tint = picture.Tint };
    }

    public async Task<EditorialPicture> BuildPictureAsync(ContentOutline outline, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(outline);

        var items = await textItemsQuery.GetAsync([.. ItemKeys(outline).Take(1)], ItemChartDays, cancellationToken);
        return items.Count == 0 ? FindPicture(outline.FrontMatter, outline.UrlPath) : BuildItemTile(outline, items[0]).Picture;
    }

    /// <summary>The items a text opens with. A glossary term of no game in particular opens with none: the price of one skin says little about a word such as "reference price".</summary>
    private static IReadOnlyList<string> ItemsToShow(ContentFrontMatter frontMatter) =>
        frontMatter.Type == ContentFileType.Glossary && frontMatter.Game?.ToGameSlug() is null ? [] : frontMatter.RelatedItems;

    /// <summary>The last part of the address of a text.</summary>
    private static string AddressEnd(string urlPath) => urlPath.Trim('/').Split('/')[^1];

    /// <summary>The picture of a text without an item: the one chosen for its address, else one of its game.</summary>
    private EditorialPicture FindPicture(ContentFrontMatter frontMatter, string urlPath)
    {
        var gameSlug = frontMatter.Game?.ToGameSlug();
        var addressEnd = AddressEnd(urlPath);
        if (options.Value.Pictures.TryGetValue(addressEnd, out var picture))
        {
            return new EditorialPicture(picture, pictureColour.GetHueStep(picture));
        }

        if (options.Value.GamePictures.TryGetValue(gameSlug ?? EditorialShowcaseOptions.EveryGame, out var pictures) && pictures.Length > 0)
        {
            picture = pictures[SHA256.HashData(Encoding.UTF8.GetBytes(addressEnd))[0] % pictures.Length];
            return new EditorialPicture(picture, pictureColour.GetHueStep(picture));
        }

        return new EditorialPicture(null, gameSlug is not null && options.Value.GameTints.TryGetValue(gameSlug, out var tint) ? tint : EditorialShowcase.ReadingTint);
    }

    public async Task<IReadOnlyList<ItemGridEntry>> BuildItemsAsync(ContentDocument document, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);

        PageCurrency.UseGameOfText(GameSlug(document.FrontMatter));
        var shownPaths = document.Body.Segments
            .OfType<PartialContentSegment>()
            .Select(segment => segment.Model)
            .OfType<ItemTileBlockViewModel>()
            .SelectMany(block => block.Tiles)
            .Select(tile => tile.Url)
            .ToHashSet(StringComparer.Ordinal);
        var entries = new List<ItemGridEntry>();
        foreach (var itemSlug in document.FrontMatter.RelatedItems)
        {
            if (await itemPageQuery.GetAsync(GameSlug(document.FrontMatter), itemSlug, cancellationToken) is { } item && await FindPathAsync(item, cancellationToken) is { } path && !shownPaths.Contains(path))
            {
                entries.Add(new ItemGridEntry(
                    item.Item.Name,
                    path,
                    item.Item.ImageSourceUrl,
                    DefaultVariant(item)?.ReferencePrice?.Amount,
                    Tint: pictureColour.GetHueStep(item.Item.ImageSourceUrl, item.Game.Slug),
                    CurrencyCode: formatter.GameCurrencyCode));
            }
        }

        return entries;
    }

    public async Task<IReadOnlyList<EditorialTile>> BuildTilesAsync(IEnumerable<string> urlPaths, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(urlPaths);

        var outlines = new List<ContentOutline>();
        foreach (var urlPath in urlPaths)
        {
            if (await contentDocuments.GetOutlineAsync(urlPath, cancellationToken) is { } outline)
            {
                outlines.Add(outline);
            }
        }

        var items = (await textItemsQuery.GetAsync([.. outlines.SelectMany(ItemKeys).Distinct()], ItemChartDays, cancellationToken)).ToDictionary(item => item.Key);
        var tiles = new List<EditorialTile>();
        foreach (var outline in outlines)
        {
            var item = ItemKeys(outline).Select(key => items.GetValueOrDefault(key)).FirstOrDefault(candidate => candidate is not null);
            var (picture, closes) = item is null ? await BuildTileWithoutItemAsync(outline, cancellationToken) : BuildItemTile(outline, item);
            tiles.Add(new EditorialTile(new ItemGraphTileContent(
                outline.FrontMatter.Title,
                outline.UrlPath,
                picture.ImageKey,
                picture.Tint,
                DailyCloses: closes,
                Caption: text["ReadingTime", ReadingTime.Minutes(outline.WordCount)].Value), outline.FrontMatter.Description));
        }

        return tiles;
    }

    private static IEnumerable<TextItemKey> ItemKeys(ContentOutline outline) =>
        ItemsToShow(outline.FrontMatter).Select(itemSlug => new TextItemKey(GameSlug(outline.FrontMatter), itemSlug));

    private (EditorialPicture Picture, IReadOnlyList<decimal> Closes) BuildItemTile(ContentOutline outline, TextItemReadModel item)
    {
        var picture = string.IsNullOrEmpty(item.ImageSourceUrl)
            ? FindPicture(outline.FrontMatter, outline.UrlPath)
            : new EditorialPicture(item.ImageSourceUrl, pictureColour.GetHueStep(item.ImageSourceUrl, item.Key.GameSlug));
        return (picture, item.Closes.Count < SvgChartRenderer.MinimumPoints ? [] : [.. item.Closes.Select(close => close.Value)]);
    }

    /// <summary>Only a text without an item needs its body here, for the line of its own chart.</summary>
    private async Task<(EditorialPicture Picture, IReadOnlyList<decimal> Closes)> BuildTileWithoutItemAsync(ContentOutline outline, CancellationToken cancellationToken)
    {
        if (await contentDocuments.GetByUrlPathAsync(outline.UrlPath, cancellationToken) is not { } document)
        {
            return (FindPicture(outline.FrontMatter, outline.UrlPath), []);
        }

        var showcase = await BuildAsync(document, cancellationToken);
        return (new EditorialPicture(showcase.ImageKey, showcase.Tint), [.. showcase.Points.Select(point => point.Value)]);
    }

    private async Task<EditorialShowcase> BuildItemShowcaseAsync(ContentDocument document, ItemPageReadModel item, CancellationToken cancellationToken)
    {
        var variant = DefaultVariant(item);
        var price = variant?.ReferencePrice?.Amount;
        var points = price is null ? [] : await ReadItemLineAsync(document, item.Item.Slug, cancellationToken);
        var path = await FindPathAsync(item, cancellationToken);
        var picture = string.IsNullOrEmpty(item.Item.ImageSourceUrl)
            ? FindPicture(document.FrontMatter, document.UrlPath)
            : new EditorialPicture(item.Item.ImageSourceUrl, pictureColour.GetHueStep(item.Item.ImageSourceUrl, item.Game.Slug));
        return new EditorialShowcase(
            picture.ImageKey,
            picture.Tint,
            points,
            formatter.PageNumberFormat,
            price is null ? null : FormatStagePrice(price.Value),
            ChangePercent(points),
            ChangeWindow(points),
            BuildSubject(item, variant),
            price is null ? null : new DateTimeOffset(DateTime.SpecifyKind(variant!.ReferencePrice!.ObservedAtUtc, DateTimeKind.Utc)),
            path is null ? null : text["ItemAction"].Value,
            path);
    }

    /// <summary>A price in the currency of a game can have eleven digits, so it is shortened from 100,000 upwards.</summary>
    private string FormatStagePrice(decimal price) =>
        formatter.GameCurrencyCode is null ? formatter.FormatPrice(price) : formatter.FormatCompactPrice(price);

    /// <summary>What the number is; only the name when there is no number.</summary>
    private string BuildSubject(ItemPageReadModel item, ItemPageVariantReadModel? variant)
    {
        if (variant?.ReferencePrice is null)
        {
            return item.Item.Name;
        }

        return item.Variants.Count < 2
            ? text["ItemPrice", item.Item.Name].Value
            : text["ItemPriceWithVariant", item.Item.Name, variant.Label].Value;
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

    /// <summary>The line of an index or of the market value, which the article itself draws further down.</summary>
    private EditorialShowcase BuildChartShowcase(ChartBlockChart chart)
    {
        if (chart.Series.Count < SvgChartRenderer.MinimumPoints)
        {
            return EditorialShowcase.Empty;
        }

        var isIndex = chart.Unit == ChartUnit.IndexPoints;
        var latest = chart.Series[^1].Value;
        return new EditorialShowcase(
            ImageKey: null,
            EditorialShowcase.ReadingTint,
            chart.Series,
            isIndex ? new StageNumberFormat(Decimals: 2) : formatter.PageNumberFormat,
            isIndex ? formatter.FormatIndexValue(latest) : formatter.FormatPrice(latest),
            ChangePercent(chart.Series),
            ChangeWindow(chart.Series),
            chart.Title,
            UpdatedAt: null,
            chart.Index is null ? null : text["IndexAction"].Value,
            chart.Index?.ConstituentsUrl.Split('#')[0]);
    }

    private async Task<IReadOnlyList<ChartPoint>> ReadItemLineAsync(ContentDocument document, string itemSlug, CancellationToken cancellationToken)
    {
        var invocation = new ShortCodeInvocation("chart", ["item", itemSlug, ItemChartRange], IsBlock: true);
        var resolver = shortCodeResolvers.FirstOrDefault(candidate => candidate.CanResolve(invocation));
        var result = resolver is null
            ? null
            : await resolver.ResolveAsync(invocation, new ShortCodeContext(document.UrlPath, GameSlug(document.FrontMatter)), cancellationToken);
        return result is BlockShortCodeResult { Model: ChartBlockViewModel chart } ? chart.Select(rangeValue: null).Series : [];
    }

    /// <summary>The game whose items the document names; Counter-Strike 2 when it is about all games.</summary>
    private static string GameSlug(ContentFrontMatter frontMatter) => frontMatter.Game?.ToGameSlug() ?? Cs2GameSlug;

    private bool HasChange(IReadOnlyList<ChartPoint> points) =>
        points.Count >= 2 && points[^1].Date.DayNumber - points[0].Date.DayNumber >= options.Value.MinimumChangeDays;

    private decimal? ChangePercent(IReadOnlyList<ChartPoint> points) =>
        !HasChange(points) || points[0].Value == 0m ? null : (points[^1].Value - points[0].Value) / points[0].Value * 100m;

    private string? ChangeWindow(IReadOnlyList<ChartPoint> points) =>
        !HasChange(points) ? null : text["ChangeWindow", (points[^1].Date.DayNumber - points[0].Date.DayNumber).ToString(CultureInfo.InvariantCulture)].Value;

    private static ItemPageVariantReadModel? DefaultVariant(ItemPageReadModel item) =>
        item.Variants.FirstOrDefault(variant => variant.Identifier == item.DefaultVariantIdentifier);
}
