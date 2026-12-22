using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Catalogue;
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

/// <summary>One fee that is confirmed for both marketplaces.</summary>
public sealed record ComparisonFeeRow(string Name, string First, string Second);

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

    /// <summary>Shared items that cost the same on both.</summary>
    public int EqualCount => Comparison.OverlapCount - Comparison.CheaperCountFirst - Comparison.CheaperCountSecond;

    /// <summary>The fees that are confirmed for both; a fee of one alone compares nothing.</summary>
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

        var indexState = await indexStates.ResolveAsync(ComparisonPath(firstSlug, secondSlug), cancellationToken);
        if (indexState == IndexState.Hidden)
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
        OtherComparisons = await BuildOtherComparisonsAsync(marketplaces, comparison, cancellationToken);
        var updatedAtUtc = marketplaces
            .Where(marketplace => IsOneOf(comparison, marketplace.MarketplaceIdentifier))
            .Max(marketplace => marketplace.LastSeenAtUtc);
        var firstHue = options.Value.StageHue(comparison.First.Slug);
        var secondHue = options.Value.StageHue(comparison.Second.Slug);
        FirstStage = BuildStage(comparison, comparison.First, comparison.CheaperCountFirst, CheaperOnFirst is [var firstGap, ..] ? firstGap : null, firstHue);
        SecondStage = BuildStage(comparison, comparison.Second, comparison.CheaperCountSecond, CheaperOnSecond is [var secondGap, ..] ? secondGap : null, secondHue == firstHue ? null : secondHue);

        FillMetadata(comparison, updatedAtUtc, indexState);
        return Page();
    }

    private static int? CoverageOf(IReadOnlyList<MarketplaceListEntryReadModel> marketplaces, MarketplaceVersusMarketplaceReadModel marketplace) =>
        marketplaces.FirstOrDefault(entry => entry.MarketplaceIdentifier == marketplace.Identifier)?.ItemCoverage is > 0 and var coverage ? coverage : null;

    private static bool IsOneOf(MarketplaceVersusReadModel comparison, short identifier) =>
        identifier == comparison.First.Identifier || identifier == comparison.Second.Identifier;

    private void FillMetadata(MarketplaceVersusReadModel comparison, DateTime? updatedAtUtc, IndexState indexState)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["first"] = comparison.First.Name,
            ["second"] = comparison.Second.Name,
        };
        Heading = pagePatternBuilder.BuildHeading(PagePatternType.Comparison, values);

        this.SetPageType(WebPageTypes.MarketplaceComparison);
        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.Comparison, values);
        Metadata.Description = comparison.OverlapCount == 0
            ? text["DescriptionWithoutPrices", comparison.First.Name, comparison.Second.Name].Value
            : LeaderDescription(comparison);
        Metadata.CanonicalPath = ComparisonPath(comparison.First.Slug, comparison.Second.Slug);
        Metadata.IndexState = indexState;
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

    /// <summary>Not the playbook's description pattern: it always names the first marketplace and promises payout methods and listing depth.</summary>
    private string LeaderDescription(MarketplaceVersusReadModel comparison)
    {
        var isFirst = comparison.CheaperCountFirst >= comparison.CheaperCountSecond;
        var (leader, other, count) = isFirst
            ? (comparison.First, comparison.Second, comparison.CheaperCountFirst)
            : (comparison.Second, comparison.First, comparison.CheaperCountSecond);
        return text[
            "Description",
            leader.Name,
            formatter.FormatSharePercent((decimal)count / comparison.OverlapCount * Hundred),
            formatter.FormatCount(comparison.OverlapCount, CountContext.Table),
            other.Name].Value;
    }

    private MarketplaceVisit VisitOf(MarketplaceVersusMarketplaceReadModel marketplace) =>
        new(marketplace.Name, linkBuilder.Build(marketplace.Slug, null, null, AffiliatePlacement.MarketplaceProfile));

    private StageContent BuildStage(
        MarketplaceVersusReadModel comparison,
        MarketplaceVersusMarketplaceReadModel marketplace,
        int cheaperCount,
        ItemGridEntry? largestGap,
        int? hue) => new(
            marketplace.Name,
            Lead: largestGap is null
                ? null
                : text["LargestGap", largestGap.Name, formatter.FormatPrice(largestGap.Price), largestGap.Note!].Value,
            ImageKey: largestGap?.ImageKey,
            Tint: hue,
            Number: comparison.OverlapCount == 0 ? null : formatter.FormatSharePercent((decimal)cheaperCount / comparison.OverlapCount * Hundred),
            Note: comparison.OverlapCount == 0
                ? text["NoOverlap"].Value
                : text["CheaperNote", formatter.FormatCount(cheaperCount, CountContext.Table), formatter.FormatCount(comparison.OverlapCount, CountContext.Table)].Value);

    private string VerdictText(ComparisonVerdict verdict) => verdict.Kind switch
    {
        ComparisonVerdictKind.LowerPrice => text["Verdict.LowerPrice", formatter.FormatSharePercent(verdict.Value), verdict.Marketplace, verdict.OtherMarketplace].Value,
        ComparisonVerdictKind.LowerSellerFee => text["Verdict.LowerSellerFee", verdict.Marketplace, formatter.FormatSharePercent(verdict.Value), verdict.OtherMarketplace, formatter.FormatSharePercent(verdict.OtherValue!.Value)].Value,
        _ => text["Verdict.LargerCoverage", verdict.Marketplace, formatter.FormatCount((long)verdict.Value, CountContext.Table), verdict.OtherMarketplace, formatter.FormatCount((long)verdict.OtherValue!.Value, CountContext.Table)].Value,
    };

    /// <summary>The largest gaps in favour of one marketplace, one card per item: its price there and how far that is below the other.</summary>
    private List<ItemGridEntry> BuildCards(MarketplaceVersusReadModel comparison, bool cheaperOnFirst) => comparison.SampleItems
        .Where(item => !string.IsNullOrEmpty(item.ImageSourceUrl))
        .Where(item => cheaperOnFirst ? item.FirstPrice.Amount < item.SecondPrice.Amount : item.SecondPrice.Amount < item.FirstPrice.Amount)
        .Select(item => (Item: item, Lower: cheaperOnFirst ? item.FirstPrice.Amount : item.SecondPrice.Amount, Higher: cheaperOnFirst ? item.SecondPrice.Amount : item.FirstPrice.Amount))
        .OrderByDescending(gap => (gap.Higher - gap.Lower) / gap.Higher)
        .DistinctBy(gap => gap.Item.ItemSlug)
        .Take(options.Value.GapCardCount / 2)
        .Select(gap => new ItemGridEntry(
            VariantLabels.Shown(gap.Item.VariantLabel) is { } label ? text["ItemWithVariant", gap.Item.ItemName, label].Value : gap.Item.ItemName,
            ItemPageBodyBuilder.ItemPath(gap.Item.GameSlug, gap.Item.ItemSlug),
            gap.Item.ImageSourceUrl,
            gap.Lower,
            Note: text["Gap", formatter.FormatSharePercent((gap.Higher - gap.Lower) / gap.Higher * Hundred), cheaperOnFirst ? comparison.Second.Name : comparison.First.Name].Value,
            WatchPath: ItemGridEntry.NotWatchable))
        .ToList();

    private List<ComparisonFeeRow> BuildFeeRows(MarketplaceVersusReadModel comparison)
    {
        var first = comparison.First.Fees;
        var second = comparison.Second.Fees;
        if (!first.IsConfirmed || !second.IsConfirmed)
        {
            return [];
        }

        var fees = new (string Key, decimal? First, decimal? Second)[]
        {
            ("SellerFee", first.Schedule.SellerFeePercent, second.Schedule.SellerFeePercent),
            ("BuyerFee", first.Schedule.BuyerFeePercent, second.Schedule.BuyerFeePercent),
            ("DepositFee", first.Schedule.DepositFeePercent, second.Schedule.DepositFeePercent),
            ("WithdrawalFee", first.Schedule.WithdrawalFeePercent, second.Schedule.WithdrawalFeePercent),
        };
        return fees
            .Where(fee => fee.First is not null && fee.Second is not null)
            .Select(fee => new ComparisonFeeRow(text[fee.Key].Value, formatter.FormatSharePercent(fee.First!.Value), formatter.FormatSharePercent(fee.Second!.Value)))
            .ToList();
    }

    /// <summary>The comparisons that are served and share a marketplace with this one: the indexed ones first, then those with the most items.</summary>
    private async Task<IReadOnlyList<(string Text, string Path)>> BuildOtherComparisonsAsync(
        IReadOnlyList<MarketplaceListEntryReadModel> marketplaces, MarketplaceVersusReadModel comparison, CancellationToken cancellationToken)
    {
        var candidates = marketplaces
            .Where(other => !IsOneOf(comparison, other.MarketplaceIdentifier) && other.ItemCoverage > 0)
            .OrderByDescending(other => other.ItemCoverage)
            .ThenBy(other => other.Slug, StringComparer.Ordinal)
            .SelectMany(other => new[] { comparison.First, comparison.Second }.Select(side =>
            {
                var sideComesFirst = string.CompareOrdinal(side.Slug, other.Slug) < 0;
                return (Text: text["Pair", sideComesFirst ? side.Name : other.Name, sideComesFirst ? other.Name : side.Name].Value, Path: ComparisonPath(side.Slug, other.Slug));
            }));

        var served = new List<(string Text, string Path, IndexState State)>();
        foreach (var candidate in candidates)
        {
            var state = await indexStates.ResolveAsync(candidate.Path, cancellationToken);
            if (state != IndexState.Hidden)
            {
                served.Add((candidate.Text, candidate.Path, state));
            }
        }

        return served
            .OrderByDescending(candidate => candidate.State == IndexState.Indexable)
            .Take(options.Value.OtherComparisonLinkCount)
            .Select(candidate => (candidate.Text, candidate.Path))
            .ToList();
    }
}
