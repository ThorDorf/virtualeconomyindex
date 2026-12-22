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
    private const string HighestBidKey = "highest-bid";
    private const string AfterFeesKey = "after-fees";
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

        // On a tie a known total goes before an ask whose buyer fee is not confirmed.
        var lowestOffer = offers
            .Where(offer => KnownPrice(offer) is not null)
            .OrderBy(KnownPrice)
            .ThenBy(offer => offer.TotalBuyerPrice is null)
            .FirstOrDefault();

        // A column that says nothing new is left out: no marketplace adds a buyer fee, or none publishes buy orders.
        var hasBuyerFees = offers.Any(offer => offer.TotalBuyerPrice is { } total && total != offer.LowestAsk);
        var unconfirmed = offers.Where(offer => offer.TotalBuyerPrice is null && offer.LowestAsk is not null).Select(offer => offer.Name).ToList();
        var hasBids = offers.Any(offer => offer.HighestBid is not null);

        var now = clock.UtcNow;
        var rows = offers.Select(offer =>
        {
            var listingsText = offer.Listings is null ? null : formatter.FormatCount(offer.Listings.Value, CountContext.Table);
            var summaryParts = new List<string>();
            if (hasBuyerFees && offer.TotalBuyerPrice is not null)
            {
                summaryParts.Add(localizer["SummaryAfterFees", formatter.FormatPrice(offer.TotalBuyerPrice)].Value);
            }

            if (offer.Listings is not null)
            {
                summaryParts.Add(localizer["SummaryListings", listingsText!].Value);
            }

            return new MarketplaceComparisonRowModel(
                Offer: offer,
                IsLowest: ReferenceEquals(offer, lowestOffer) && offer.TotalBuyerPrice is not null,
                IsStale: formatter.GetFreshnessLevel(offer.ObservedAt, now) == FreshnessLevel.Stale,
                Rel: offer.IsAffiliate ? AffiliateRel : PlainRel,
                ActionText: localizer["ViewOn", offer.Name].Value,
                ListingsText: listingsText,
                SummaryText: string.Concat(summaryParts.Select(part => part + " · ")));
        }).ToArray();

        ColumnDefinition[] columns =
        [
            new("marketplace", localizer["ColumnMarketplace"].Value),
            new("lowest-ask", localizer["ColumnLowestAsk"].Value, Numeric: true),
            new(HighestBidKey, localizer["ColumnHighestBid"].Value, Numeric: true, Priority: 3),
            new(AfterFeesKey, localizer["ColumnAfterFees"].Value, Numeric: true, Priority: 2),
            new("listings", localizer["ColumnListings"].Value, Numeric: true, Priority: 3),
            new("updated", localizer["ColumnUpdated"].Value, Priority: 3),
            new("action", localizer["ColumnAction"].Value),
        ];

        var model = new MarketplaceComparisonTableViewModel(
            Caption: localizer["Caption", itemName].Value,
            Columns: columns.Where(column => (hasBids || column.Key != HighestBidKey) && (hasBuyerFees || column.Key != AfterFeesKey)).ToArray(),
            Rows: rows,
            Sort: sort,
            HasBuyerFees: hasBuyerFees,
            UnconfirmedFeesText: unconfirmed.Count == 0 ? null : localizer["UnconfirmedFees", string.Join(", ", unconfirmed)].Value,
            MethodologyUrl: methodologyUrl,
            MethodologyText: localizer["Methodology"].Value,
            LowestText: localizer["Lowest"].Value,
            SponsoredText: localizer["Sponsored"].Value,
            AffiliateLabel: localizer["AffiliateLabel"].Value,
            ActionShortText: localizer["ViewShort"].Value,
            OpensInNewTab: localizer["OpensInNewTab"].Value,
            MissingValue: formatter.MissingValueHtml());

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/MarketplaceComparisonTable/Default.cshtml", model);
    }

    private static decimal? KnownPrice(MarketplaceOffer offer) => offer.TotalBuyerPrice ?? offer.LowestAsk;
}
