using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;

/// <summary>
/// The cross-marketplace price table of item pages (design document section 4.3, decisions PROD-1, MON-5, DATA-3). It
/// renders the offers in the order given and never sorts: the page passes them by total buyer price ascending. The
/// "Lowest" badge marks the lowest total buyer price, and is left out while an offer whose buyer fee is not confirmed asks
/// less than that total. Affiliate status changes neither order nor badge.
/// </summary>
public sealed class MarketplaceComparisonTableViewComponent : ViewComponent
{
    public const string DisclosureUrl = "/legal/affiliate-disclosure/";

    private const string AffiliateRel = "sponsored nofollow noopener";
    private const string PlainRel = "nofollow noopener";

    private readonly IStringLocalizer<MarketplaceComparisonTableViewComponent> localizer;
    private readonly IDisplayFormatter formatter;
    private readonly IDisplayClock clock;

    public MarketplaceComparisonTableViewComponent(
        IStringLocalizer<MarketplaceComparisonTableViewComponent> localizer,
        IDisplayFormatter formatter,
        IDisplayClock clock)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Builds the table.</summary>
    /// <param name="offers">The offers, ordered by total buyer price ascending. Required.</param>
    /// <param name="itemName">The item's name, for the caption. Required.</param>
    /// <param name="methodologyUrl">The page that explains the price after fees. Required (binding addition).</param>
    /// <param name="sort">The active sort, passed to the DataTable.</param>
    public IViewComponentResult Invoke(
        IReadOnlyList<MarketplaceOffer> offers,
        string itemName,
        string methodologyUrl,
        SortState? sort = null)
    {
        ArgumentNullException.ThrowIfNull(offers);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemName);
        ArgumentException.ThrowIfNullOrWhiteSpace(methodologyUrl);

        var lowestIndex = -1;
        for (var index = 0; index < offers.Count; index++)
        {
            ArgumentNullException.ThrowIfNull(offers[index]);
            var price = KnownPrice(offers[index]);
            if (price is not null && (lowestIndex < 0 || price < KnownPrice(offers[lowestIndex])))
            {
                lowestIndex = index;
            }
        }

        var now = clock.UtcNow;
        var rows = offers.Select((offer, index) =>
        {
            var listingsText = offer.Listings is null ? null : formatter.FormatCount(offer.Listings.Value, CountContext.Table);
            var afterFeesSummary = offer.TotalBuyerPrice is null
                ? localizer["FeeNotConfirmed"].Value
                : localizer["SummaryAfterFees", formatter.FormatPrice(offer.TotalBuyerPrice)].Value;
            var summaryParts = new List<string> { afterFeesSummary };
            if (offer.Listings is not null)
            {
                summaryParts.Add(localizer["SummaryListings", listingsText!].Value);
            }

            return new MarketplaceComparisonRowModel(
                Offer: offer,
                IsLowest: index == lowestIndex && offer.TotalBuyerPrice is not null,
                IsStale: formatter.GetFreshnessLevel(offer.ObservedAt, now) == FreshnessLevel.Stale,
                Rel: offer.IsAffiliate ? AffiliateRel : PlainRel,
                ActionText: localizer["ViewOn", offer.Name].Value,
                ListingsText: listingsText,
                SummaryText: string.Join(" · ", summaryParts) + " · ",
                FeeNotConfirmedText: offer.TotalBuyerPrice is null ? localizer["FeeNotConfirmed"].Value : null);
        }).ToArray();

        ColumnDefinition[] columns =
        [
            new("marketplace", localizer["ColumnMarketplace"].Value),
            new("lowest-ask", localizer["ColumnLowestAsk"].Value, Numeric: true),
            new("highest-bid", localizer["ColumnHighestBid"].Value, Numeric: true, Priority: 3),
            new("after-fees", localizer["ColumnAfterFees"].Value, Numeric: true, Priority: 2),
            new("listings", localizer["ColumnListings"].Value, Numeric: true, Priority: 3),
            new("updated", localizer["ColumnUpdated"].Value, Priority: 3),
            new("action", localizer["ColumnAction"].Value),
        ];

        var model = new MarketplaceComparisonTableViewModel(
            Caption: localizer["Caption", itemName].Value,
            Columns: columns,
            Rows: rows,
            Sort: sort,
            MethodologyUrl: methodologyUrl,
            MethodologyText: localizer["Methodology"].Value,
            DisclosureSentence: localizer["Disclosure"].Value,
            DisclosureLinkText: localizer["DisclosureLink"].Value,
            DisclosureUrl: DisclosureUrl,
            LowestText: localizer["Lowest"].Value,
            SponsoredText: localizer["Sponsored"].Value,
            AffiliateLabel: localizer["AffiliateLabel"].Value,
            OpensInNewTab: localizer["OpensInNewTab"].Value,
            MissingValue: formatter.MissingValueHtml());

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/MarketplaceComparisonTable/Default.cshtml", model);
    }

    private static decimal? KnownPrice(MarketplaceOffer offer) => offer.TotalBuyerPrice ?? offer.LowestAsk;
}
