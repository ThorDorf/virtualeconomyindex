using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ShareBars;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.List;

/// <summary>One marketplace of the list. <paramref name="ProfilePath"/> is <c>null</c> while the profile page is not served.</summary>
public sealed record MarketplaceListRow(MarketplaceListEntryReadModel Marketplace, string? ProfilePath);

/// <summary>One link to the comparison of two marketplaces.</summary>
public sealed record MarketplaceListComparison(string Title, string Text, string Path);

/// <summary>
/// The marketplace list <c>/marketplaces/</c> (task WEB-035). The order never depends on affiliate status (decision MON-5):
/// the page does not read it.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Marketplace)]
public sealed class MarketplaceListModel(
    IMarketplaceListQuery marketplaceListQuery,
    IPageIndexStateResolver indexStates,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IOptions<MarketplaceProfileOptions> profileOptions,
    IStringLocalizer<MarketplaceListModel> text) : PublicPageModel
{
    private const decimal Hundred = 100m;

    /// <summary>The headers of the table are the links, so no choice needs a text of its own.</summary>
    private static readonly IReadOnlyList<SortChoice> Choices =
    [
        new("cheapest", DataTableUrlBuilder.DescendingValue, string.Empty),
        new("cheapest", DataTableUrlBuilder.AscendingValue, string.Empty),
        new("name", DataTableUrlBuilder.AscendingValue, string.Empty),
        new("name", DataTableUrlBuilder.DescendingValue, string.Empty),
        new("seller-fee", DataTableUrlBuilder.AscendingValue, string.Empty),
        new("seller-fee", DataTableUrlBuilder.DescendingValue, string.Empty),
        new("items", DataTableUrlBuilder.DescendingValue, string.Empty),
        new("items", DataTableUrlBuilder.AscendingValue, string.Empty),
    ];

    public IReadOnlyList<MarketplaceListRow> Rows { get; private set; } = [];

    public ListSort Sort { get; private set; } = null!;

    public StageContent Stage { get; private set; } = null!;

    /// <summary>The marketplaces by the share of items that are cheapest there, largest first; empty before the first prices.</summary>
    public IReadOnlyList<ShareBar> Bars { get; private set; } = [];

    /// <summary>The pairs with the most prices, as links to their comparison.</summary>
    public IReadOnlyList<MarketplaceListComparison> Comparisons { get; private set; } = [];

    public SortState TableSort => new(
        Sort.Current.Sort,
        Sort.Current.Direction == DataTableUrlBuilder.DescendingValue ? SortDirection.Descending : SortDirection.Ascending);

    public string BarePath => MarketplaceProfileModel.MarketplaceListPath;

    public string Heading { get; private set; } = string.Empty;

    public string FeeMethodologyPath => profileOptions.Value.FeeMethodologyPath;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (ListSort.Parse(Request.Query, Choices) is not { } sort)
        {
            return NotFound();
        }

        var read = await marketplaceListQuery.GetAsync(cancellationToken);
        Sort = sort;

        // The read model is ordered by name, and these orders are stable.
        // An unknown fee comes last in both directions.
        var isDescending = sort.Current.Direction == DataTableUrlBuilder.DescendingValue;
        var knownFeesFirst = read.Marketplaces.OrderBy(entry => !entry.Fees.IsConfirmed || entry.Fees.Schedule.SellerFeePercent is null);
        IEnumerable<MarketplaceListEntryReadModel> ordered = (sort.Current.Sort, isDescending) switch
        {
            ("seller-fee", false) => knownFeesFirst.ThenBy(entry => entry.Fees.Schedule.SellerFeePercent),
            ("seller-fee", true) => knownFeesFirst.ThenByDescending(entry => entry.Fees.Schedule.SellerFeePercent),
            ("items", false) => read.Marketplaces.OrderBy(entry => entry.ItemCoverage),
            ("items", true) => read.Marketplaces.OrderByDescending(entry => entry.ItemCoverage),
            ("cheapest", false) => read.Marketplaces.OrderBy(entry => entry.CheapestShare),
            ("cheapest", true) => read.Marketplaces.OrderByDescending(entry => entry.CheapestShare),
            (_, true) => read.Marketplaces.Reverse(),
            _ => read.Marketplaces,
        };

        var rows = new List<MarketplaceListRow>();
        foreach (var entry in ordered)
        {
            var path = MarketplaceProfileModel.MarketplaceListPath + entry.Slug + "/";
            var state = await indexStates.ResolveAsync(path, cancellationToken);
            rows.Add(new MarketplaceListRow(entry, state == IndexState.Hidden ? null : path));
        }

        Rows = rows;
        Heading = text["Heading"].Value;

        this.SetPageType(WebPageTypes.MarketplaceList);
        Metadata.CacheTags.Add(CacheTags.PricesAll);
        foreach (var entry in read.Marketplaces)
        {
            Metadata.CacheTags.Add(CacheTags.Marketplace(entry.MarketplaceIdentifier));
        }

        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = read.Marketplaces.Count == 1
            ? text["DescriptionOne"].Value
            : text["Description", read.Marketplaces.Count.ToString(CultureInfo.InvariantCulture)].Value;
        Metadata.CanonicalPath = BarePath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = read.Marketplaces.Max(entry => entry.LastSeenAtUtc);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbMarketplaces"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));

        BuildStage(rows);
        Comparisons = await BuildComparisonsAsync(rows, cancellationToken);

        return Page();
    }

    private void BuildStage(List<MarketplaceListRow> rows)
    {
        var ranked = rows.Where(row => row.Marketplace.ItemCoverage > 0)
            .OrderByDescending(row => row.Marketplace.CheapestShare)
            .ThenBy(row => row.Marketplace.Name, StringComparer.Ordinal)
            .ToList();
        var leader = ranked.FirstOrDefault(row => row.Marketplace.CheapestCount > 0)?.Marketplace;

        Stage = new StageContent(
            Heading,
            Lead: text["Lead"].Value,
            Tint: leader is null ? null : profileOptions.Value.StageHue(leader.Slug),
            Number: leader is null ? null : formatter.FormatSharePercent(leader.CheapestShare * Hundred),
            Note: leader is null ? null : text["LeaderNote", leader.Name].Value,
            UpdatedAt: Metadata.ContentModifiedAtUtc is { } updatedAt ? new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)) : null,
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
        Bars = leader is null
            ? []
            : ranked.Select(row => new ShareBar(
                row.Marketplace.Name,
                row.Marketplace.CheapestShare * Hundred,
                formatter.FormatSharePercent(row.Marketplace.CheapestShare * Hundred),
                row.ProfilePath)).ToList();
    }

    /// <summary>Pairs in the order of the smaller coverage of the two, so that the pairs with the most to compare come first.</summary>
    private async Task<IReadOnlyList<MarketplaceListComparison>> BuildComparisonsAsync(List<MarketplaceListRow> rows, CancellationToken cancellationToken)
    {
        var priced = rows.Where(row => row.Marketplace.ItemCoverage > 0)
            .Select(row => row.Marketplace)
            .OrderByDescending(marketplace => marketplace.ItemCoverage)
            .ThenBy(marketplace => marketplace.Slug, StringComparer.Ordinal)
            .ToList();
        var pairs = priced
            .SelectMany((second, index) => priced.Take(index).Select(first => (First: first, Second: second)))
            .Select(pair => string.CompareOrdinal(pair.First.Slug, pair.Second.Slug) < 0 ? pair : (First: pair.Second, Second: pair.First));

        var comparisons = new List<MarketplaceListComparison>();
        foreach (var (first, second) in pairs)
        {
            if (comparisons.Count == profileOptions.Value.ComparisonLinkCount)
            {
                break;
            }

            var path = MarketplaceComparisonModel.ComparisonPath(first.Slug, second.Slug);
            if (await indexStates.ResolveAsync(path, cancellationToken) != IndexState.Hidden)
            {
                comparisons.Add(new MarketplaceListComparison(
                    text["ComparisonTitle", first.Name, second.Name].Value,
                    text[
                        "ComparisonText",
                        formatter.FormatCount(first.ItemCoverage, CountContext.Table),
                        formatter.FormatCount(second.ItemCoverage, CountContext.Table)].Value,
                    path));
            }
        }

        return comparisons;
    }
}
