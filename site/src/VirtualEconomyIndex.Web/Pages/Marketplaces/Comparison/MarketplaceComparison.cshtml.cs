using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

/// <summary>One fee of both marketplaces; a text is <c>null</c> while the fee is not confirmed.</summary>
public sealed record ComparisonFeeRow(string Name, string? First, string? Second);

/// <summary>
/// Two marketplaces side by side, <c>/marketplaces/{a}-vs-{b}/</c> (task WEB-038; product specification section 3.13). The
/// alphabetical order of the slugs is the only address; the other order redirects to it.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Marketplace)]
public sealed class MarketplaceComparisonModel(
    IMarketplaceVersusQuery versusQuery,
    IMarketplaceListQuery marketplaceListQuery,
    IPageIndexStateResolver indexStates,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<MarketplaceComparisonModel> text,
    IOptions<MarketplaceProfileOptions> options) : PublicPageModel
{
    private const decimal Hundred = 100m;

    public MarketplaceVersusReadModel Comparison { get; private set; } = null!;

    public string Heading { get; private set; } = string.Empty;

    public StageContent FirstStage { get; private set; } = null!;

    public StageContent SecondStage { get; private set; } = null!;

    public MarketplaceVisit FirstVisit { get; private set; } = null!;

    public MarketplaceVisit SecondVisit { get; private set; } = null!;

    public IReadOnlyList<string> Verdict { get; private set; } = [];

    public IReadOnlyList<ItemGridEntry> CheaperOnFirst { get; private set; } = [];

    public IReadOnlyList<ItemGridEntry> CheaperOnSecond { get; private set; } = [];

    /// <summary>Empty while no fee of either marketplace is confirmed.</summary>
    public IReadOnlyList<ComparisonFeeRow> FeeRows { get; private set; } = [];

    /// <summary>Items with a current price on each marketplace; <c>null</c> while there are none.</summary>
    public int? FirstCoverage { get; private set; }

    public int? SecondCoverage { get; private set; }

    /// <summary>Up to four other comparisons that share a marketplace with this one (playbook section 6.2).</summary>
    public IReadOnlyList<(string Text, string Path)> OtherComparisons { get; private set; } = [];

    public string FeeMethodologyPath => options.Value.FeeMethodologyPath;

    /// <summary>The one address of a pair, whatever the order of the arguments.</summary>
    public static string ComparisonPath(string slug, string otherSlug) => string.CompareOrdinal(slug, otherSlug) < 0
        ? ProfilePath(slug + "-vs-" + otherSlug)
        : ProfilePath(otherSlug + "-vs-" + slug);

    public static string ProfilePath(string slug) => MarketplaceProfileModel.MarketplaceListPath + slug + "/";

    public async Task<IActionResult> OnGetAsync(string firstSlug, string secondSlug, CancellationToken cancellationToken)
    {
        if (string.Equals(firstSlug, secondSlug, StringComparison.Ordinal))
        {
            return NotFound();
        }

        if (string.CompareOrdinal(firstSlug, secondSlug) > 0)
        {
            return RedirectPermanent(ComparisonPath(firstSlug, secondSlug));
        }

        var comparison = await versusQuery.GetAsync(firstSlug, secondSlug, cancellationToken);
        if (comparison is null)
        {
            return NotFound();
        }

        Comparison = comparison;
        var marketplaces = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces;
        FirstCoverage = CoverageOf(marketplaces, comparison.First);
        SecondCoverage = CoverageOf(marketplaces, comparison.Second);
        FirstVisit = VisitOf(comparison.First);
        SecondVisit = VisitOf(comparison.Second);
        Verdict = ComparisonVerdictBuilder.Build(comparison, FirstCoverage, SecondCoverage).Select(VerdictText).ToList();
        CheaperOnFirst = BuildCards(comparison, cheaperOnFirst: true);
        CheaperOnSecond = BuildCards(comparison, cheaperOnFirst: false);
        FeeRows = BuildFeeRows(comparison);
        OtherComparisons = BuildOtherComparisons(marketplaces, comparison);
        var updatedAtUtc = marketplaces
            .Where(marketplace => IsOneOf(comparison, marketplace.MarketplaceIdentifier))
            .Max(marketplace => marketplace.LastSeenAtUtc);
        var firstHue = options.Value.StageHue(comparison.First.Slug);
        var secondHue = options.Value.StageHue(comparison.Second.Slug);
        FirstStage = BuildStage(comparison, comparison.First, comparison.CheaperCountFirst, CheaperOnFirst is [var firstGap, ..] ? firstGap : null, firstHue, updatedAtUtc);
        SecondStage = BuildStage(comparison, comparison.Second, comparison.CheaperCountSecond, CheaperOnSecond is [var secondGap, ..] ? secondGap : null, secondHue == firstHue ? null : secondHue, updatedAtUtc);

        await FillMetadataAsync(comparison, updatedAtUtc, cancellationToken);
        return Page();
    }

    private static int? CoverageOf(IReadOnlyList<MarketplaceListEntryReadModel> marketplaces, MarketplaceVersusMarketplaceReadModel marketplace) =>
        marketplaces.FirstOrDefault(entry => entry.MarketplaceIdentifier == marketplace.Identifier)?.ItemCoverage is > 0 and var coverage ? coverage : null;

    private static bool IsOneOf(MarketplaceVersusReadModel comparison, short identifier) =>
        identifier == comparison.First.Identifier || identifier == comparison.Second.Identifier;

    private async Task FillMetadataAsync(MarketplaceVersusReadModel comparison, DateTime? updatedAtUtc, CancellationToken cancellationToken)
    {
        var share = comparison.OverlapCount == 0 ? 0m : (decimal)comparison.CheaperCountFirst / comparison.OverlapCount * Hundred;
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["first"] = comparison.First.Name,
            ["second"] = comparison.Second.Name,
            ["percentage"] = decimal.Round(share, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture),
            ["count"] = formatter.FormatCount(comparison.OverlapCount, CountContext.Table),
        };
        Heading = pagePatternBuilder.BuildHeading(PagePatternType.Comparison, values);

        this.SetPageType(WebPageTypes.MarketplaceComparison);
        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.Comparison, values);
        Metadata.Description = comparison.OverlapCount == 0
            ? text["DescriptionWithoutPrices", comparison.First.Name, comparison.Second.Name].Value
            : pagePatternBuilder.BuildDescription(PagePatternType.Comparison, values);
        Metadata.CanonicalPath = ComparisonPath(comparison.First.Slug, comparison.Second.Slug);
        Metadata.IndexState = await IndexStateAsync(comparison, cancellationToken);
        Metadata.ContentModifiedAtUtc = updatedAtUtc;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbMarketplaces"].Value, MarketplaceProfileModel.MarketplaceListPath),
            new BreadcrumbEntry(Heading, null),
        ];
        Metadata.CacheTags.Add(CacheTags.Marketplace(comparison.First.Identifier));
        Metadata.CacheTags.Add(CacheTags.Marketplace(comparison.Second.Identifier));
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));
    }

    /// <summary>
    /// The gate of playbook section 2.2: both profiles indexable and enough items priced on both. No job stores a state for a
    /// pair yet, so the page applies the gate itself. A pair that does not pass is served but kept out of search engines.
    /// </summary>
    private async Task<IndexState> IndexStateAsync(MarketplaceVersusReadModel comparison, CancellationToken cancellationToken) =>
        comparison.OverlapCount >= options.Value.MinimumSharedItemCount
        && await indexStates.ResolveAsync(ProfilePath(comparison.First.Slug), cancellationToken) == IndexState.Indexable
        && await indexStates.ResolveAsync(ProfilePath(comparison.Second.Slug), cancellationToken) == IndexState.Indexable
            ? IndexState.Indexable
            : IndexState.NoIndex;

    private MarketplaceVisit VisitOf(MarketplaceVersusMarketplaceReadModel marketplace) =>
        new(marketplace.Name, linkBuilder.Build(marketplace.Slug, null, null, AffiliatePlacement.MarketplaceProfile));

    private StageContent BuildStage(
        MarketplaceVersusReadModel comparison,
        MarketplaceVersusMarketplaceReadModel marketplace,
        int cheaperCount,
        ItemGridEntry? largestGap,
        int? hue,
        DateTime? updatedAtUtc) => new(
            marketplace.Name,
            Lead: largestGap is null
                ? null
                : text["LargestGap", largestGap.Name, formatter.FormatPrice(largestGap.Price), formatter.FormatSharePercent(-largestGap.ChangePercent!.Value), marketplace == comparison.First ? comparison.Second.Name : comparison.First.Name].Value,
            ImageKey: largestGap?.ImageKey,
            Tint: hue,
            Number: comparison.OverlapCount == 0 ? null : formatter.FormatSharePercent((decimal)cheaperCount / comparison.OverlapCount * Hundred),
            Note: comparison.OverlapCount == 0
                ? text["NoOverlap"].Value
                : text["CheaperNote", formatter.FormatCount(cheaperCount, CountContext.Table), formatter.FormatCount(comparison.OverlapCount, CountContext.Table)].Value,
            UpdatedAt: updatedAtUtc is { } atUtc ? new DateTimeOffset(DateTime.SpecifyKind(atUtc, DateTimeKind.Utc)) : null);

    private string VerdictText(ComparisonVerdict verdict) => verdict.Kind switch
    {
        ComparisonVerdictKind.LowerPrice => text["Verdict.LowerPrice", formatter.FormatSharePercent(verdict.Value), verdict.Marketplace, verdict.OtherMarketplace].Value,
        ComparisonVerdictKind.LowerSellerFee => text["Verdict.LowerSellerFee", verdict.Marketplace, formatter.FormatSharePercent(verdict.Value), verdict.OtherMarketplace, formatter.FormatSharePercent(verdict.OtherValue!.Value)].Value,
        _ => text["Verdict.LargerCoverage", verdict.Marketplace, formatter.FormatCount((long)verdict.Value, CountContext.Table), verdict.OtherMarketplace, formatter.FormatCount((long)verdict.OtherValue!.Value, CountContext.Table)].Value,
    };

    /// <summary>The largest gaps in favour of one marketplace, one card per item: its price there and how far that is below the other.</summary>
    private List<ItemGridEntry> BuildCards(MarketplaceVersusReadModel comparison, bool cheaperOnFirst) => comparison.SampleItems
        .Where(item => cheaperOnFirst ? item.FirstPrice.Amount < item.SecondPrice.Amount : item.SecondPrice.Amount < item.FirstPrice.Amount)
        .Select(item => (Item: item, Lower: cheaperOnFirst ? item.FirstPrice.Amount : item.SecondPrice.Amount, Higher: cheaperOnFirst ? item.SecondPrice.Amount : item.FirstPrice.Amount))
        .OrderByDescending(gap => (gap.Higher - gap.Lower) / gap.Higher)
        .DistinctBy(gap => gap.Item.ItemSlug)
        .Take(options.Value.GapCardCount / 2)
        .Select(gap => new ItemGridEntry(
            string.IsNullOrWhiteSpace(gap.Item.VariantLabel) ? gap.Item.ItemName : text["ItemWithVariant", gap.Item.ItemName, gap.Item.VariantLabel].Value,
            ItemPageBodyBuilder.ItemPath(gap.Item.GameSlug, gap.Item.ItemSlug),
            gap.Item.ImageSourceUrl,
            gap.Lower,
            -(gap.Higher - gap.Lower) / gap.Higher * Hundred,
            text["GapWindow", cheaperOnFirst ? comparison.Second.Name : comparison.First.Name].Value))
        .ToList();

    private List<ComparisonFeeRow> BuildFeeRows(MarketplaceVersusReadModel comparison)
    {
        var first = comparison.First.Fees;
        var second = comparison.Second.Fees;
        string? Text(bool confirmed, decimal? percent) => confirmed && percent is { } known ? formatter.FormatSharePercent(known) : null;
        ComparisonFeeRow Row(string key, decimal? firstPercent, decimal? secondPercent) =>
            new(text[key].Value, Text(first.IsConfirmed, firstPercent), Text(second.IsConfirmed, secondPercent));

        return new[]
        {
            Row("SellerFee", first.Schedule.SellerFeePercent, second.Schedule.SellerFeePercent),
            Row("BuyerFee", first.Schedule.BuyerFeePercent, second.Schedule.BuyerFeePercent),
            Row("DepositFee", first.Schedule.DepositFeePercent, second.Schedule.DepositFeePercent),
            Row("WithdrawalFee", first.Schedule.WithdrawalFeePercent, second.Schedule.WithdrawalFeePercent),
        }.Where(row => row.First is not null || row.Second is not null).ToList();
    }

    private List<(string Text, string Path)> BuildOtherComparisons(IReadOnlyList<MarketplaceListEntryReadModel> marketplaces, MarketplaceVersusReadModel comparison)
    {
        const int MaximumLinks = 4;

        return marketplaces
            .Where(other => !IsOneOf(comparison, other.MarketplaceIdentifier) && other.ItemCoverage > 0)
            .OrderByDescending(other => other.ItemCoverage)
            .ThenBy(other => other.Slug, StringComparer.Ordinal)
            .SelectMany(other => new[] { comparison.First, comparison.Second }.Select(side =>
            {
                var sideComesFirst = string.CompareOrdinal(side.Slug, other.Slug) < 0;
                return (text["Pair", sideComesFirst ? side.Name : other.Name, sideComesFirst ? other.Name : side.Name].Value, ComparisonPath(side.Slug, other.Slug));
            }))
            .Take(MaximumLinks)
            .ToList();
    }
}
