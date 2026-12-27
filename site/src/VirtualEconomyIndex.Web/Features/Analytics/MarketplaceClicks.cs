namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>The clicks to one marketplace, and how many of them carried our referral code and so can earn money.</summary>
public sealed record MarketplaceClicks(string MarketplaceName, long Clicks, long EarningClicks);
