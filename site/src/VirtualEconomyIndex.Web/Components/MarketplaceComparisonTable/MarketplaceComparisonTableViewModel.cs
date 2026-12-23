using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;

/// <summary>The values the MarketplaceComparisonTable markup is written from; every value is resolved by <see cref="MarketplaceComparisonTableViewComponent"/>.</summary>
public sealed record MarketplaceComparisonTableViewModel(
    string Caption,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<MarketplaceComparisonRowModel> Rows,
    SortState? Sort,
    bool HasBuyerFees,
    string? UnconfirmedFeesText,
    string MethodologyUrl,
    string MethodologyText,
    string LowestText,
    string SponsoredText,
    string AffiliateLabel,
    string ActionShortText,
    string OpensInNewTab,
    IHtmlContent MissingValue);
