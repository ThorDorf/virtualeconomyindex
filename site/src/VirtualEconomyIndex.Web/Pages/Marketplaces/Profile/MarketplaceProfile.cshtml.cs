using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.ShareBars;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Pages.Games.Markets;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>
/// The marketplace profile <c>/marketplaces/{marketplace}/</c> (task WEB-036; product specification section 3.12,
/// sections 1 to 3) and the host of the later sections. The page shows only what
/// <see cref="MarketplacePageReadModel"/> holds; fees that are not confirmed are never shown as numbers.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Marketplace)]
public sealed class MarketplaceProfileModel(
    IMarketplacePageQuery marketplacePageQuery,
    IMarketplaceListQuery marketplaceListQuery,
    IGameListQuery gameListQuery,
    MarketsReader marketsReader,
    IPageSectionLoader<MarketplaceProfileContext> sectionLoader,
    IPageIndexStateResolver indexStates,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<MarketplaceProfileModel> text,
    IOptions<MarketplaceProfileOptions> options) : PublicPageModel
{
    public const string MarketplaceListPath = "/marketplaces/";

    private const decimal Hundred = 100m;

    public MarketplacePageReadModel Marketplace { get; private set; } = null!;

    public string Heading { get; private set; } = string.Empty;

    /// <summary>The newest price observation the read model holds; <c>null</c> when it holds none.</summary>
    public DateTime? DataUpdatedAtUtc { get; private set; }

    /// <summary>The opening of the page; the view adds the button to the marketplace.</summary>
    public StageContent Stage { get; private set; } = null!;

    /// <summary>The share of items that cost least here, in whole percent.</summary>
    public int CheapestPercent { get; private set; }

    /// <summary>Which items the shares count.</summary>
    public string? SharesNote { get; private set; }

    /// <summary>The other marketplaces by the share of items that are cheapest there; each leads to the comparison with this one.</summary>
    public IReadOnlyList<ShareBar> Bars { get; private set; } = [];

    /// <summary>Items that are cheapest here, with what they save against the next cheapest marketplace.</summary>
    public IReadOnlyList<ItemGridEntry> CheapestItems { get; private set; } = [];

    public OutboundMarketplaceLink VisitLink { get; private set; } = null!;

    /// <summary>Empty while no fee is confirmed.</summary>
    public IReadOnlyList<MarketplaceProfileFeeRow> FeeRows { get; private set; } = [];

    public string FeeMethodologyPath => options.Value.FeeMethodologyPath;

    /// <summary><c>null</c> when the history has fewer than two points: the section is then omitted.</summary>
    public MarketplaceProfilePriceLevel? PriceLevel { get; private set; }

    public IReadOnlyList<MarketplaceProfileCoverageRow> CoverageRows { get; private set; } = [];

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string marketplaceSlug, string? range, CancellationToken cancellationToken)
    {
        // The free ranges are those of the item page: 7, 30 and 90 days.
        if (!ItemPageContextFactory.TryParseRange(range, out var chartRange))
        {
            return NotFound();
        }

        var page = await marketplacePageQuery.GetAsync(marketplaceSlug, cancellationToken);
        if (page is null)
        {
            return NotFound();
        }

        Marketplace = page;
        var marketplace = page.Marketplace;
        var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["marketplace"] = marketplace.Name };
        Heading = pagePatternBuilder.BuildHeading(PagePatternType.Marketplace, values);
        DataUpdatedAtUtc = page.CheapestItems.Select(item => (DateTime?)item.Price.ObservedAtUtc)
            .Concat(page.CoverageByGame.Select(coverage => coverage.LastSeenAtUtc))
            .Max();
        FeeRows = BuildFeeRows(page);
        PriceLevel = BuildPriceLevel(page, chartRange);
        CoverageRows = page.CoverageByGame
            .Select(coverage => new MarketplaceProfileCoverageRow(
                coverage.GameName,
                formatter.FormatCount(coverage.PricedVariantCount, CountContext.Table),
                formatter.FormatCount(coverage.VariantCount, CountContext.Table)))
            .ToList();
        VisitLink = linkBuilder.Build(marketplace.Slug, null, null, AffiliatePlacement.MarketplaceProfile);
        CheapestItems = BuildCheapestItems(page);
        var mainGame = (await gameListQuery.GetAsync(cancellationToken)).Games is [var first, ..] ? first : null;
        var shares = mainGame is null ? null : await marketsReader.ReadCheapestSharesAsync(mainGame.Slug, cancellationToken);
        CheapestPercent = PercentOf(marketplace.Name, page.CheapestShare);
        SharesNote = shares is null ? null : text["SharesNote", marketsReader.SmallestPriceText].Value;
        var others = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces.Where(other => other.MarketplaceIdentifier != marketplace.Identifier && other.ItemCoverage > 0);
        Bars = await BuildBarsAsync(page, others.Select(other => (other, PercentOf(other.Name, other.CheapestShare))), cancellationToken);
        Sections = await sectionLoader.LoadAsync(new MarketplaceProfileContext(page), cancellationToken);

        this.SetPageType(WebPageTypes.MarketplaceProfile);
        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.Marketplace, values);
        // Not the playbook's description pattern: it states a price level the read model does not hold.
        Metadata.Description = text["Description", marketplace.Name].Value;
        Metadata.CanonicalPath = MarketplaceListPath + marketplace.Slug + "/";
        Metadata.IndexState = page.IndexState;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbMarketplaces"].Value, MarketplaceListPath),
            new BreadcrumbEntry(marketplace.Name, null),
        ];
        Metadata.CacheTags.Add(CacheTags.Marketplace(marketplace.Identifier));
        Metadata.ContentModifiedAtUtc = DataUpdatedAtUtc;
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));
        Stage = BuildStage(page, mainGame?.Name ?? string.Empty);

        Metadata.OpenGraph.Card = new PageShareCard(Heading, CheapestItems.Select(item => new PageShareCardTile(item.ImageKey)));
        return Page();

        int PercentOf(string name, decimal shareOfAll) => shares is null ? (int)Math.Round(shareOfAll * Hundred) : shares.GetValueOrDefault(name);
    }

    private static string PercentText(int percent) => string.Create(CultureInfo.InvariantCulture, $"{percent}%");

    private StageContent BuildStage(MarketplacePageReadModel page, string gameName) => new(
        Heading,
        Tint: options.Value.StageHue(page.Marketplace.Slug),
        Number: CheapestPercent > 0 ? PercentText(CheapestPercent) : null,
        Note: CheapestPercent > 0 ? text["ShareNote", gameName].Value : text["NoShareNote"].Value,
        UpdatedAt: DataUpdatedAtUtc is { } updatedAt ? new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)) : null,
        Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());

    /// <summary>The other marketplaces with current prices; each leads to its comparison with this one, once that page is served.</summary>
    private async Task<IReadOnlyList<ShareBar>> BuildBarsAsync(
        MarketplacePageReadModel page, IEnumerable<(MarketplaceListEntryReadModel Marketplace, int Percent)> others, CancellationToken cancellationToken)
    {
        var bars = new List<ShareBar>();
        foreach (var (other, percent) in others.OrderByDescending(other => other.Percent).ThenBy(other => other.Marketplace.Name, StringComparer.Ordinal))
        {
            var path = MarketplaceComparisonModel.ComparisonPath(page.Marketplace.Slug, other.Slug);
            var isServed = await indexStates.ResolveAsync(path, cancellationToken) != IndexState.Hidden;
            bars.Add(new ShareBar(
                other.Name,
                percent,
                PercentText(percent),
                isServed ? path : null,
                isServed ? text["CompareWith", page.Marketplace.Name].Value : null));
        }

        return bars;
    }

    /// <summary>One card per item: the variant with the largest saving. An item without a picture would be an empty frame.</summary>
    private List<ItemGridEntry> BuildCheapestItems(MarketplacePageReadModel page) => page.CheapestItems
        .Where(item => item.SavingPercent > 0m && !string.IsNullOrEmpty(item.ImageSourceUrl))
        .DistinctBy(item => item.ItemSlug)
        .Take(options.Value.CheapestItemCount)
        .Select(item => new ItemGridEntry(
            item.ItemName,
            ItemPageBodyBuilder.VersionPath(ItemPageBodyBuilder.ItemPath(item.GameSlug, item.ItemSlug), item.VariantLabel, item.VariantSlug),
            item.ImageSourceUrl,
            item.Price.Amount,
            Note: ItemGridEntry.NoteOf(VariantLabels.Shown(item.VariantLabel), text["Saving", formatter.FormatSharePercent(item.SavingPercent)].Value),
            WatchPath: ItemPageBodyBuilder.VariantPath(item.GameSlug, item.ItemSlug, item.VariantSlug)))
        .ToList();

    private List<MarketplaceProfileFeeRow> BuildFeeRows(MarketplacePageReadModel page)
    {
        var fees = page.Fees;
        if (!fees.IsConfirmed)
        {
            return [];
        }

        var lastChecked = fees.VerifiedOn is { } date
            ? formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero))
            : text["NotYetChecked"].Value;

        // A fee in words, such as one with steps, goes before its number. A fee that is not known has no row: neither an
        // amount nor a date would be true.
        var rows = new (string Key, decimal? Percent, string? Note)[]
        {
            ("SellerFee", fees.Schedule.SellerFeePercent, fees.Notes.Seller),
            ("BuyerFee", fees.Schedule.BuyerFeePercent, fees.Notes.Buyer),
            ("DepositFee", fees.Schedule.DepositFeePercent, fees.Notes.Deposit),
            ("WithdrawalFee", fees.Schedule.WithdrawalFeePercent, fees.Notes.Withdrawal),
        };
        return rows
            .Where(row => row.Percent is not null || row.Note is not null)
            .Select(row => new MarketplaceProfileFeeRow(text[row.Key].Value, row.Note ?? formatter.FormatSharePercent(row.Percent!.Value), lastChecked))
            .ToList();
    }

    private MarketplaceProfilePriceLevel? BuildPriceLevel(MarketplacePageReadModel page, ChartRange range)
    {
        if (page.CheapestShareHistory.Count < 2)
        {
            return null;
        }

        var days = range switch
        {
            ChartRange.SevenDays => 7,
            ChartRange.ThirtyDays => 30,
            _ => 90,
        };
        var ordered = page.CheapestShareHistory.OrderBy(point => point.Date).ToList();
        var after = ordered[^1].Date.AddDays(-days);
        var points = ordered
            .Where(point => point.Date > after)
            .Select(point => new ChartPoint(point.Date, point.Share * Hundred))
            .ToList();

        return new MarketplaceProfilePriceLevel(
            points,
            text["PriceLevelChartTitle", page.Marketplace.Name].Value,
            text[
                "PriceLevelChartSummary",
                page.Marketplace.Name,
                formatter.FormatSharePercent(points[^1].Value),
                formatter.FormatSharePercent(points[0].Value)].Value,
            range);
    }
}
