using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Fees;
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

    /// <summary>The same measures of both, one round each.</summary>
    public IReadOnlyList<ComparisonRoundRow> Rounds { get; private set; } = [];

    /// <summary>The fees that one number cannot state on at least one side, both sides in a sentence.</summary>
    public IReadOnlyList<string> FeesInWords { get; private set; } = [];

    public IReadOnlyList<ItemGridEntry> CheaperOnFirst { get; private set; } = [];

    public IReadOnlyList<ItemGridEntry> CheaperOnSecond { get; private set; } = [];

    /// <summary>Shared items that cost the same on both.</summary>
    public int EqualCount => Comparison.OverlapCount - Comparison.CheaperCountFirst - Comparison.CheaperCountSecond;

    /// <summary>Whether the fees of both are confirmed; a fee of one alone compares nothing.</summary>
    public bool HasFees => Comparison.First.Fees.IsConfirmed && Comparison.Second.Fees.IsConfirmed;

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
        FirstVisit = VisitOf(comparison.First);
        SecondVisit = VisitOf(comparison.Second);
        Rounds = ComparisonRoundBuilder
            .Build(comparison, CoverageOf(marketplaces, comparison.First), CoverageOf(marketplaces, comparison.Second))
            .Select(round => RowOf(comparison, round))
            .ToList();
        FeesInWords = BuildFeesInWords(comparison);
        CheaperOnFirst = BuildCards(comparison, cheaperOnFirst: true);
        CheaperOnSecond = BuildCards(comparison, cheaperOnFirst: false);
        OtherComparisons = await BuildOtherComparisonsAsync(marketplaces, comparison, cancellationToken);
        var updatedAtUtc = marketplaces
            .Where(marketplace => IsOneOf(comparison, marketplace.MarketplaceIdentifier))
            .Max(marketplace => marketplace.LastSeenAtUtc);
        var firstHue = options.Value.StageHue(comparison.First.Slug);
        var secondHue = options.Value.StageHue(comparison.Second.Slug);
        FirstStage = BuildStage(comparison, comparison.First, comparison.CheaperCountFirst, CheaperOnFirst is [var firstGap, ..] ? firstGap : null, firstHue);
        SecondStage = BuildStage(comparison, comparison.Second, comparison.CheaperCountSecond, CheaperOnSecond is [var secondGap, ..] ? secondGap : null, secondHue == firstHue ? null : secondHue);

        FillMetadata(comparison, updatedAtUtc, indexState);
        Metadata.OpenGraph.Card = new PageShareCard(Heading, CheaperOnFirst.Take(1).Concat(CheaperOnSecond.Take(1)).Concat(CheaperOnFirst.Skip(1)).Select(item => new PageShareCardTile(item.ImageKey)), 2);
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

    private ComparisonRoundRow RowOf(MarketplaceVersusReadModel comparison, ComparisonRound round)
    {
        Func<decimal, string> format = round.Kind switch
        {
            ComparisonRoundKind.Price => value => formatter.FormatPrice(value),
            ComparisonRoundKind.Coverage => value => formatter.FormatCount((long)value, CountContext.Table),
            _ => value => formatter.FormatSharePercent(value),
        };
        return new ComparisonRoundRow(
            text["Round." + round.Kind].Value,
            format(round.First),
            format(round.Second),
            BarOf(round.First),
            BarOf(round.Second),
            round.Better,
            RoundText(comparison, round));

        decimal BarOf(decimal value) => round.Largest == 0m ? 0m : value / round.Largest * Hundred;
    }

    private string? RoundText(MarketplaceVersusReadModel comparison, ComparisonRound round)
    {
        var first = comparison.First;
        var second = comparison.Second;
        if (round.Kind == ComparisonRoundKind.Price)
        {
            return round.Better switch
            {
                ComparisonSide.First => text["PriceText", formatter.FormatSharePercent(round.Second - round.First), first.Name, second.Name].Value,
                ComparisonSide.Second => text["PriceText", formatter.FormatSharePercent(round.First - round.Second), second.Name, first.Name].Value,
                _ => text["PriceTextEqual"].Value,
            };
        }

        if (round.Kind == ComparisonRoundKind.Coverage)
        {
            return text["CoverageText", formatter.FormatCount(comparison.OverlapCount, CountContext.Table)].Value;
        }

        // A fee that varies is explained in words.
        var notes = new[] { (first.Name, Note: NoteOf(first.Fees.Notes, round.Kind)), (second.Name, Note: NoteOf(second.Fees.Notes, round.Kind)) }
            .Where(side => side.Note is not null)
            .Select(side => text["FeeNote", side.Name, side.Note!].Value)
            .ToList();
        return notes.Count == 0 ? null : string.Join(' ', notes);
    }

    private List<string> BuildFeesInWords(MarketplaceVersusReadModel comparison)
    {
        if (!HasFees)
        {
            return [];
        }

        var first = comparison.First.Fees;
        var second = comparison.Second.Fees;
        var fees = new (ComparisonRoundKind Kind, decimal? First, decimal? Second)[]
        {
            (ComparisonRoundKind.SellerFee, first.Schedule.SellerFeePercent, second.Schedule.SellerFeePercent),
            (ComparisonRoundKind.BuyerFee, first.Schedule.BuyerFeePercent, second.Schedule.BuyerFeePercent),
            (ComparisonRoundKind.DepositFee, first.Schedule.DepositFeePercent, second.Schedule.DepositFeePercent),
            (ComparisonRoundKind.WithdrawalFee, first.Schedule.WithdrawalFeePercent, second.Schedule.WithdrawalFeePercent),
        };
        return fees
            .Where(fee => fee.First is null || fee.Second is null)
            .Select(fee => (fee.Kind, First: WordsOf(first, fee.Kind, fee.First), Second: WordsOf(second, fee.Kind, fee.Second)))
            .Where(fee => fee.First is not null && fee.Second is not null)
            .Select(fee => text["FeeInWords", text["Round." + fee.Kind].Value, comparison.First.Name, fee.First!, comparison.Second.Name, fee.Second!].Value)
            .ToList();

        string? WordsOf(MarketplaceFeeSettings fees, ComparisonRoundKind kind, decimal? percent) =>
            NoteOf(fees.Notes, kind) ?? (percent is { } value ? formatter.FormatSharePercent(value) : null);
    }

    private static string? NoteOf(MarketplaceFeeNotes notes, ComparisonRoundKind kind) => kind switch
    {
        ComparisonRoundKind.SellerFee => notes.Seller,
        ComparisonRoundKind.BuyerFee => notes.Buyer,
        ComparisonRoundKind.DepositFee => notes.Deposit,
        ComparisonRoundKind.WithdrawalFee => notes.Withdrawal,
        _ => null,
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
            gap.Item.ItemName,
            ItemPageBodyBuilder.VersionPath(ItemPageBodyBuilder.ItemPath(gap.Item.GameSlug, gap.Item.ItemSlug), gap.Item.VariantLabel, gap.Item.VariantSlug),
            gap.Item.ImageSourceUrl,
            gap.Lower,
            Note: ItemGridEntry.NoteOf(VariantLabels.Shown(gap.Item.VariantLabel), text["Gap", formatter.FormatSharePercent((gap.Higher - gap.Lower) / gap.Higher * Hundred), cheaperOnFirst ? comparison.Second.Name : comparison.First.Name].Value),
            WatchPath: ItemGridEntry.NotWatchable))
        .ToList();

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
