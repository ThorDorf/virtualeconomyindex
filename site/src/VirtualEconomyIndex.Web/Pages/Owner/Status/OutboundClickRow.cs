namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>The clicks through <c>/go/</c> to one marketplace in the days of the page-view table, and how many of them carried a referral code.</summary>
public sealed record OutboundClickRow(string MarketplaceName, long ClickCount, long AffiliateClickCount);
