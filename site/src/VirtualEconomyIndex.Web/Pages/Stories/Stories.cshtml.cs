using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>
/// <c>/stories/</c>: where viewers of our short videos land. It shows the thing of every video, so that they find theirs;
/// <c>/stories/&lt;story&gt;/</c> opens on one, with what its thing costs today.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class StoriesModel(
    StoryReader reader,
    IPagePatternBuilder pagePatternBuilder,
    IItemPictureColour pictureColour,
    IItemImageUrlProvider imageUrls,
    IDisplayFormatter formatter,
    TimeProvider timeProvider,
    IStringLocalizer<StoriesModel> text) : PublicPageModel
{
    /// <summary>The picture size for a browser that does not choose one itself.</summary>
    private const int CardPictureSize = 512;

    /// <summary>The story of the address, or null on the page of all stories.</summary>
    public StageContent? Stage { get; private set; }

    /// <summary>The items to look at after this one.</summary>
    public IReadOnlyList<ItemGraphTileContent> NextItems { get; private set; } = [];

    /// <summary>All stories, without the one of the address.</summary>
    public IReadOnlyList<PricedStory> OtherStories { get; private set; } = [];

    public IStringLocalizer<StoriesModel> Text => text;

    public async Task<IActionResult> OnGetAsync(string? storySlug, CancellationToken cancellationToken)
    {
        var stories = await reader.ReadAsync(cancellationToken);
        var shown = storySlug is null ? null : stories.FirstOrDefault(story => story.Slug == storySlug);
        if (shown is null && storySlug is not null)
        {
            return NotFound();
        }

        this.SetPageType(WebPageTypes.ItemList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(storySlug is null ? text["PageTitle"].Value : shown!.Story.Title);
        Metadata.Description = storySlug is null ? text["PageDescription"].Value : shown!.Story.Lead;
        Metadata.CanonicalPath = storySlug is null ? StoryPaths.All : shown!.Path;
        // The page of one story says little that the page of its item does not say.
        Metadata.IndexState = storySlug is null ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Heading"].Value, storySlug is null ? null : StoryPaths.All)];
        if (shown is null)
        {
            OtherStories = stories;
            if (stories is [var newest, ..])
            {
                Metadata.OpenGraph.Card = CardOf(newest);
            }

            return Page();
        }

        var item = shown.Item;
        var card = shown.Story.IsCard ? CardOf(item) : null;
        Stage = new StageContent(
            shown.Story.Title,
            Lead: shown.Story.Lead,
            ImageKey: card is null ? item.ImageSourceUrl : null,
            ImageAlternativeText: item.ItemName,
            Tint: pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug),
            Number: PriceOf(item),
            Note: shown.Story.PriceNote,
            UpdatedAt: item is { IsPriceCurrent: true, PriceCalculatedAtUtc: { } calculated } ? new DateTimeOffset(calculated) : null,
            Points: PointsOf(item),
            PointFormat: WatchlistViewBuilder.FormatOf(formatter.FormatPrice(0m, item.CurrencyCode)),
            ActionText: shown.Story.ActionText ?? text["StageAction"].Value,
            ActionUrl: shown.Story.ActionPath ?? WatchlistViewBuilder.PageUrl(item),
            Cards: card is null ? null : [card]);
        NextItems = [.. (await reader.ReadItemsAsync(shown.Story.NextItemPaths, cancellationToken)).Select(next => TileOf(next, next.ItemName, WatchlistViewBuilder.PageUrl(next)) with { Note = next.GameSlug == item.GameSlug ? null : next.GameName })];
        OtherStories = [.. stories.Where(story => story != shown)];
        Metadata.OpenGraph.Card = CardOf(shown);
        return Page();
    }

    private PageShareCard CardOf(PricedStory story) =>
        new(story.Story.Title, [new PageShareCardTile(story.Item.ImageSourceUrl, formatter.FormatCardPrice(story.Item.Price!.Value, story.Item.CurrencyCode))]);

    private ItemGraphTileContent TileOf(WatchedItemReadModel item, string name, string address) => new(
        name,
        address,
        item.ImageSourceUrl,
        pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug),
        DailyCloses: [.. PointsOf(item).Select(point => point.Value)])
    {
        ValueText = PriceOf(item),
    };

    private TradingCardContent? CardOf(WatchedItemReadModel item) =>
        imageUrls.GetUrl(item.ImageSourceUrl, CardPictureSize) is { } url && imageUrls.GetCardSourceSet(item.ImageSourceUrl) is { } sourceSet
            ? new TradingCardContent(
                item.ItemName,
                null,
                null,
                null,
                [],
                new TradingCardLook(pictureColour.GetHueStep(item.ImageSourceUrl, item.GameSlug), TradingCardTone.Rich, TradingCardFrame.Tinted, TradingCardFoil.None))
            {
                Picture = new TradingCardPicture(url, sourceSet, IsMain: true),
            }
            : null;

    public string PriceOf(WatchedItemReadModel item) => formatter.FormatPrice(item.Price, item.CurrencyCode);

    private List<ChartPoint> PointsOf(WatchedItemReadModel item) =>
        WatchlistViewBuilder.BuildPoints(item, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime));
}
