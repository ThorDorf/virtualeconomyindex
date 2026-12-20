using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;

/// <summary>The values the MarketplaceComparisonTable markup is written from; every value is resolved by <see cref="MarketplaceComparisonTableViewComponent"/>.</summary>
public sealed record MarketplaceComparisonTableViewModel(
    string Caption,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<MarketplaceComparisonRowModel> Rows,
    SortState? Sort,
    string MethodologyUrl,
    string MethodologyText,
    string DisclosureSentence,
    string DisclosureLinkText,
    string DisclosureUrl,
    string LowestText,
    string SponsoredText,
    string AffiliateLabel,
    string OpensInNewTab,
    IHtmlContent MissingValue);
