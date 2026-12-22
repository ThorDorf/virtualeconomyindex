using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Site;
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
    IOptions<MarketplaceProfileOptions> profileOptions,
    IStringLocalizer<MarketplaceListModel> text) : PublicPageModel
{
    private static readonly IReadOnlyList<SortChoice> Choices =
    [
        new("name", "ascending", "SortName"),
        new("seller-fee", "ascending", "SortSellerFee"),
        new("items", "descending", "SortItems"),
        new("cheapest", "descending", "SortCheapest"),
    ];

    public IReadOnlyList<MarketplaceListRow> Rows { get; private set; } = [];

    public ListSort Sort { get; private set; } = null!;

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

        return Page();
    }
}
