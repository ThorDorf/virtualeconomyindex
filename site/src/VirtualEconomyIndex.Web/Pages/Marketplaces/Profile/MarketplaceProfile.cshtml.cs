using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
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
    IPageSectionLoader<MarketplaceProfileContext> sectionLoader,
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

    public IReadOnlyList<MarketplaceProfileTile> Tiles { get; private set; } = [];

    public OutboundMarketplaceLink VisitLink { get; private set; } = null!;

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
        Tiles = BuildTiles(page);
        FeeRows = BuildFeeRows(page);
        PriceLevel = BuildPriceLevel(page, chartRange);
        CoverageRows = page.CoverageByGame
            .Select(coverage => new MarketplaceProfileCoverageRow(
                coverage.GameName,
                formatter.FormatCount(coverage.PricedVariantCount, CountContext.Table),
                formatter.FormatCount(coverage.VariantCount, CountContext.Table)))
            .ToList();
        VisitLink = linkBuilder.Build(marketplace.Slug, null, null, AffiliatePlacement.MarketplaceProfile);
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

        return Page();
    }

    private List<MarketplaceProfileTile> BuildTiles(MarketplacePageReadModel page)
    {
        var tiles = new[]
        {
            FeeTile(page, "SellerFee", page.Fees.Schedule.SellerFeePercent),
            FeeTile(page, "BuyerFee", page.Fees.Schedule.BuyerFeePercent),
            FeeTile(page, "DepositFee", page.Fees.Schedule.DepositFeePercent),
            FeeTile(page, "WithdrawalFee", page.Fees.Schedule.WithdrawalFeePercent),
        }.ToList();

        var pricedCount = page.CoverageByGame.Sum(coverage => (long)coverage.PricedVariantCount);
        tiles.Add(new MarketplaceProfileTile(
            text["ItemsTracked"].Value,
            formatter.FormatCount(pricedCount, CountContext.Tile),
            formatter.FormatCount(pricedCount, CountContext.Table)));
        return tiles;
    }

    private MarketplaceProfileTile FeeTile(MarketplacePageReadModel page, string key, decimal? percent) =>
        page.Fees.IsConfirmed && percent is { } known
            ? new MarketplaceProfileTile(text[key].Value, formatter.FormatSharePercent(known))
            : new MarketplaceProfileTile(text[key].Value, string.Empty, Note: text["NotConfirmed"].Value);

    private List<MarketplaceProfileFeeRow> BuildFeeRows(MarketplacePageReadModel page)
    {
        var fees = page.Fees;
        var lastChecked = fees.VerifiedOn is { } date
            ? formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero))
            : text["NotYetChecked"].Value;

        MarketplaceProfileFeeRow Row(string key, decimal? percent) => new(
            text[key].Value,
            fees.IsConfirmed && percent is { } known ? formatter.FormatSharePercent(known) : text["NotConfirmed"].Value,
            lastChecked);

        return
        [
            Row("SellerFee", fees.Schedule.SellerFeePercent),
            Row("BuyerFee", fees.Schedule.BuyerFeePercent),
            Row("DepositFee", fees.Schedule.DepositFeePercent),
            Row("WithdrawalFee", fees.Schedule.WithdrawalFeePercent),
        ];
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
