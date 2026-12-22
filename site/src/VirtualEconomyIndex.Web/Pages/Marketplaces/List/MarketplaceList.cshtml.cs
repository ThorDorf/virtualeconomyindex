using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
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

    private static readonly IReadOnlyList<SortChoice> Choices =
    [
        new("name", "ascending", "SortName"),
        new("seller-fee", "ascending", "SortSellerFee"),
        new("items", "descending", "SortItems"),
        new("cheapest", "descending", "SortCheapest"),
    ];

    public IReadOnlyList<MarketplaceListRow> Rows { get; private set; } = [];

    public ListSort Sort { get; private set; } = null!;

    public StageContent Stage { get; private set; } = null!;

    /// <summary>The marketplaces by the share of items that are cheapest there, largest first; empty before the first prices.</summary>
    public IReadOnlyList<ShareBar> Bars { get; private set; } = [];

    /// <summary>The pairs with the most prices, as links to their comparison.</summary>
    public IReadOnlyList<MarketplaceListComparison> Comparisons { get; private set; } = [];

    public IReadOnlyList<ChoiceItem> SortChoices =>
        Sort.BuildLinks(BarePath, text).Links.Select(link => new ChoiceItem(link.Text, link.Path, link.IsCurrent)).ToList();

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
        var ordered = sort.Current.Sort switch
        {
            "seller-fee" => read.Marketplaces.OrderBy(entry => !entry.Fees.IsConfirmed || entry.Fees.Schedule.SellerFeePercent is null).ThenBy(entry => entry.Fees.Schedule.SellerFeePercent).ToList(),
            "items" => read.Marketplaces.OrderByDescending(entry => entry.ItemCoverage).ToList(),
            "cheapest" => read.Marketplaces.OrderByDescending(entry => entry.CheapestShare).ToList(),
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
        Comparisons = BuildComparisons(rows);

        return Page();
    }

    private void BuildStage(List<MarketplaceListRow> rows)
    {
        var ranked = rows.Where(row => row.Marketplace.CheapestCount > 0 || row.Marketplace.ItemCoverage > 0)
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

    private List<MarketplaceListComparison> BuildComparisons(List<MarketplaceListRow> rows)
    {
        var priced = rows.Where(row => row.ProfilePath is not null && row.Marketplace.ItemCoverage > 0)
            .Select(row => row.Marketplace)
            .OrderByDescending(marketplace => marketplace.ItemCoverage)
            .ThenBy(marketplace => marketplace.Slug, StringComparer.Ordinal)
            .ToList();

        // Pairs in the order of the smaller coverage of the two, so that the pairs with the most to compare come first.
        return priced
            .SelectMany((second, index) => priced.Take(index).Select(first => (First: first, Second: second)))
            .Take(profileOptions.Value.ComparisonLinkCount)
            .Select(pair => string.CompareOrdinal(pair.First.Slug, pair.Second.Slug) < 0 ? pair : (First: pair.Second, Second: pair.First))
            .Select(pair => new MarketplaceListComparison(
                text["ComparisonTitle", pair.First.Name, pair.Second.Name].Value,
                text[
                    "ComparisonText",
                    formatter.FormatCount(pair.First.ItemCoverage, CountContext.Table),
                    formatter.FormatCount(pair.Second.ItemCoverage, CountContext.Table)].Value,
                MarketplaceComparisonModel.ComparisonPath(pair.First.Slug, pair.Second.Slug)))
            .ToList();
    }
}
