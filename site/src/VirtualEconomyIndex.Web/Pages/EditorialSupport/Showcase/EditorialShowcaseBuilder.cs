using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.ChartShortCodes;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.Markdown;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

/// <summary>Implementation of <see cref="IEditorialShowcaseBuilder"/>. The line of an item is the one the chart code draws in a text.</summary>
public sealed class EditorialShowcaseBuilder(
    IContentDocumentService contentDocuments,
    IItemPageQuery itemPageQuery,
    IContainerPageQuery containerPageQuery,
    IEnumerable<IShortCodeResolver> shortCodeResolvers,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IOptions<EditorialShowcaseOptions> options,
    IStringLocalizer<EditorialShowcaseModule> text) : IEditorialShowcaseBuilder
{
    private const string Cs2GameSlug = "cs2";
    private const string ItemChartRange = "90-days";

    public async Task<EditorialShowcase> BuildAsync(ContentDocument document, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);

        // The numbers of this page are in the money of the game the text is about, whose slug its address does not hold.
        PageCurrency.UseGameOfText(document.FrontMatter.Game?.ToGameSlug());
        foreach (var itemSlug in document.FrontMatter.RelatedItems)
        {
            if (await itemPageQuery.GetAsync(GameSlug(document), itemSlug, cancellationToken) is { } item)
            {
                return await BuildItemShowcaseAsync(document, item, cancellationToken);
            }
        }

        var chart = document.Body.Segments.OfType<PartialContentSegment>().Select(segment => segment.Model).OfType<ChartBlockViewModel>().FirstOrDefault();
        return chart is null ? EmptyShowcase(document) : BuildChartShowcase(chart.Select(rangeValue: null));
    }

    private EditorialShowcase EmptyShowcase(ContentDocument document)
    {
        if (options.Value.Drawings.TryGetValue(document.UrlPath.Trim('/').Split('/')[^1], out var drawing))
        {
            var key = ItemDrawing.Prefix + drawing;
            return EditorialShowcase.Empty with { ImageKey = key, Tint = pictureColour.GetHueStep(key) };
        }

        return document.FrontMatter.Game?.ToGameSlug() is { } gameSlug && options.Value.GameTints.TryGetValue(gameSlug, out var tint)
            ? EditorialShowcase.Empty with { Tint = tint }
            : EditorialShowcase.Empty;
    }

    public async Task<IReadOnlyList<ItemGridEntry>> BuildItemsAsync(ContentDocument document, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);

        var entries = new List<ItemGridEntry>();
        foreach (var itemSlug in document.FrontMatter.RelatedItems)
        {
            if (await itemPageQuery.GetAsync(GameSlug(document), itemSlug, cancellationToken) is { } item && await FindPathAsync(item, cancellationToken) is { } path)
            {
                entries.Add(new ItemGridEntry(item.Item.Name, path, item.Item.ImageSourceUrl, DefaultVariant(item)?.ReferencePrice?.Amount, Tint: pictureColour.GetHueStep(item.Item.ImageSourceUrl, item.Game.Slug)));
            }
        }

        return entries;
    }

    public async Task<IReadOnlyList<EditorialTile>> BuildTilesAsync(IEnumerable<string> urlPaths, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(urlPaths);

        var tiles = new List<EditorialTile>();
        foreach (var urlPath in urlPaths)
        {
            if (await contentDocuments.GetByUrlPathAsync(urlPath, cancellationToken) is not { } document)
            {
                continue;
            }

            var showcase = await BuildAsync(document, cancellationToken);
            tiles.Add(new EditorialTile(new ItemGraphTileContent(
                document.FrontMatter.Title,
                urlPath,
                showcase.ImageKey,
                showcase.Tint,
                DailyCloses: [.. showcase.Points.Select(point => point.Value)],
                Caption: text["ReadingTime", ReadingTime.Minutes(document.Body.WordCount)].Value), document.FrontMatter.Description));
        }

        return tiles;
    }

    private async Task<EditorialShowcase> BuildItemShowcaseAsync(ContentDocument document, ItemPageReadModel item, CancellationToken cancellationToken)
    {
        var variant = DefaultVariant(item);
        var price = variant?.ReferencePrice?.Amount;
        var points = price is null ? [] : await ReadItemLineAsync(document, item.Item.Slug, cancellationToken);
        var path = await FindPathAsync(item, cancellationToken);
        return new EditorialShowcase(
            item.Item.ImageSourceUrl,
            pictureColour.GetHueStep(item.Item.ImageSourceUrl, item.Game.Slug),
            points,
            formatter.PageNumberFormat,
            price is null ? null : formatter.FormatPrice(price),
            ChangePercent(points),
            ChangeWindow(points),
            BuildSubject(item, variant),
            price is null ? null : new DateTimeOffset(DateTime.SpecifyKind(variant!.ReferencePrice!.ObservedAtUtc, DateTimeKind.Utc)),
            path is null ? null : text["ItemAction"].Value,
            path);
    }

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
            : await resolver.ResolveAsync(invocation, new ShortCodeContext(document.UrlPath, GameSlug(document)), cancellationToken);
        return result is BlockShortCodeResult { Model: ChartBlockViewModel chart } ? chart.Select(rangeValue: null).Series : [];
    }

    /// <summary>The game whose items the document names; Counter-Strike 2 when it is about all games.</summary>
    private static string GameSlug(ContentDocument document) => document.FrontMatter.Game?.ToGameSlug() ?? Cs2GameSlug;

    private bool HasChange(IReadOnlyList<ChartPoint> points) =>
        points.Count >= 2 && points[^1].Date.DayNumber - points[0].Date.DayNumber >= options.Value.MinimumChangeDays;

    private decimal? ChangePercent(IReadOnlyList<ChartPoint> points) =>
        !HasChange(points) || points[0].Value == 0m ? null : (points[^1].Value - points[0].Value) / points[0].Value * 100m;

    private string? ChangeWindow(IReadOnlyList<ChartPoint> points) =>
        !HasChange(points) ? null : text["ChangeWindow", (points[^1].Date.DayNumber - points[0].Date.DayNumber).ToString(CultureInfo.InvariantCulture)].Value;

    private static ItemPageVariantReadModel? DefaultVariant(ItemPageReadModel item) =>
        item.Variants.FirstOrDefault(variant => variant.Identifier == item.DefaultVariantIdentifier);
}
