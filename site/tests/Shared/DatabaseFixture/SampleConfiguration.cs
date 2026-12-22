using System.Globalization;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Data.Queries;

namespace VirtualEconomyIndex.Testing;

/// <summary>
/// The in-memory configuration of integration tests: the connection string and the values read models and writers read
/// (architecture section 8) as the sample data set expects them. The numbers repeat the documented defaults, so a test never
/// depends on a configuration file of a feature.
/// </summary>
public static class SampleConfiguration
{
    /// <summary>The date every sample marketplace fee was "verified on".</summary>
    public const string FeesVerifiedOnDate = "2026-12-01";

    private static readonly (string Name, string Slug, string WebsiteUrl, string MarketplaceType, string FeeModel, decimal BuyerFeePercent, decimal SellerFeePercent)[] SampleMarketplaces =
    [
        ("Skinport", "skinport", "https://skinport.com", "PeerToPeer", "Percentage", 0m, 8m),
        ("Waxpeer", "waxpeer", "https://waxpeer.com", "PeerToPeer", "Percentage", 2m, 6m),
        ("BitSkins", "bitskins", "https://bitskins.com", "PeerToPeer", "Percentage", 0m, 10m),
        ("SteamCommunityMarket", "steam-community-market", "https://steamcommunity.com/market/", "CommunityMarket", "SteamExact", 0m, 15m),
    ];

    private static readonly (string Name, int Seconds)[] CachePolicies =
    [
        (QueryCachePolicyNames.Home, 60),
        (QueryCachePolicyNames.GameHub, 120),
        (QueryCachePolicyNames.ItemList, 300),
        (QueryCachePolicyNames.ItemPage, 600),
        (QueryCachePolicyNames.Marketplace, 600),
        (QueryCachePolicyNames.Index, 300),
        (QueryCachePolicyNames.Tool, 300),
        (QueryCachePolicyNames.Editorial, 3600),
        (QueryCachePolicyNames.Sitemap, 3600),
        (QueryCachePolicyNames.ShareCard, 86400),
    ];

    /// <summary>Builds the configuration for the database at <paramref name="connectionString"/>.</summary>
    public static IConfiguration Create(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:VirtualEconomyIndex"] = connectionString,
            ["Freshness:AgeingAfterMinutes"] = "15",
            ["Freshness:StaleAfterMinutes"] = "360",
            ["Freshness:ExpiredAfterMinutes"] = "4320",
            ["ReferencePrice:MaximumAgeMinutes"] = "360",
            ["ReferencePrice:MinimumMarketplaces"] = "1",
            ["ReferencePrice:OutlierFactor"] = Decimal(2.0m),
            ["HomePage:TopItemClassKeys:0"] = "WeaponSkin",
            ["HomePage:TopItemClassKeys:1"] = "Knife",
            ["HomePage:TopItemClassKeys:2"] = "Gloves",
            ["HomePage:TopItemMinimumMarketplaces"] = "3",
            ["Movers:MinimumPrice"] = Decimal(1.00m),
            ["Movers:MinimumMarketplaces"] = "3",
            ["LinkGraph:MinimumInboundLinks"] = "5",
            ["LinkGraph:MaximumClickDepth"] = "3",
        };

        foreach (var (name, seconds) in CachePolicies)
        {
            values[$"Caching:Policies:{name}:DurationSeconds"] = Number(seconds);
        }

        foreach (var marketplace in SampleMarketplaces)
        {
            var prefix = $"Marketplaces:{marketplace.Name}";
            values[$"{prefix}:Name"] = marketplace.Name;
            values[$"{prefix}:Slug"] = marketplace.Slug;
            values[$"{prefix}:WebsiteUrl"] = marketplace.WebsiteUrl;
            values[$"{prefix}:MarketplaceType"] = marketplace.MarketplaceType;
            values[$"{prefix}:QuoteCurrencyCode"] = "USD";
            values[$"{prefix}:Fees:FeeModel"] = marketplace.FeeModel;
            values[$"{prefix}:Fees:BuyerFeePercent"] = Decimal(marketplace.BuyerFeePercent);
            values[$"{prefix}:Fees:SellerFeePercent"] = Decimal(marketplace.SellerFeePercent);
            values[$"{prefix}:Fees:VerifiedOnDate"] = FeesVerifiedOnDate;
            values[$"{prefix}:Fees:SourceUrl"] = $"{marketplace.WebsiteUrl.TrimEnd('/')}/fees";
        }

        AddPlan(values, "Free", maximumAlerts: 50, maximumPortfolios: 3, maximumWatchlists: 1, maximumWatchlistEntries: 200, historyDays: 90, hourlyHistoryDays: 0, showAdvertising: true, canExportCsv: false, csvExportsPerDay: 0, canBulkExport: false, canUseWebhooks: false, notificationsPerChannelPerDay: 20, apiTierName: "Free");
        AddPlan(values, "Plus", maximumAlerts: 500, maximumPortfolios: null, maximumWatchlists: 10, maximumWatchlistEntries: 500, historyDays: null, hourlyHistoryDays: 90, showAdvertising: false, canExportCsv: true, csvExportsPerDay: 10, canBulkExport: false, canUseWebhooks: false, notificationsPerChannelPerDay: 20, apiTierName: "Free");
        AddPlan(values, "Pro", maximumAlerts: 5000, maximumPortfolios: null, maximumWatchlists: 10, maximumWatchlistEntries: 500, historyDays: null, hourlyHistoryDays: 90, showAdvertising: false, canExportCsv: true, csvExportsPerDay: 100, canBulkExport: true, canUseWebhooks: true, notificationsPerChannelPerDay: 200, apiTierName: "Pro");

        AddApiTier(values, "Free", requestsPerMinute: 30, requestsPerDay: 500, historyDays: 90, hourlyHistoryDays: 0, maximumKeys: 1);
        AddApiTier(values, "Pro", requestsPerMinute: 120, requestsPerDay: 5000, historyDays: null, hourlyHistoryDays: 90, maximumKeys: 1);

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static void AddPlan(
        Dictionary<string, string?> values,
        string planName,
        int maximumAlerts,
        int? maximumPortfolios,
        int maximumWatchlists,
        int maximumWatchlistEntries,
        int? historyDays,
        int hourlyHistoryDays,
        bool showAdvertising,
        bool canExportCsv,
        int csvExportsPerDay,
        bool canBulkExport,
        bool canUseWebhooks,
        int notificationsPerChannelPerDay,
        string apiTierName)
    {
        var prefix = $"Plans:{planName}";
        values[$"{prefix}:MaximumAlerts"] = Number(maximumAlerts);
        values[$"{prefix}:MaximumPortfolios"] = maximumPortfolios is { } portfolios ? Number(portfolios) : null;
        values[$"{prefix}:MaximumWatchlists"] = Number(maximumWatchlists);
        values[$"{prefix}:MaximumWatchlistEntries"] = Number(maximumWatchlistEntries);
        values[$"{prefix}:HistoryDays"] = historyDays is { } days ? Number(days) : null;
        values[$"{prefix}:HourlyHistoryDays"] = Number(hourlyHistoryDays);
        values[$"{prefix}:ShowAdvertising"] = Flag(showAdvertising);
        values[$"{prefix}:CanExportCsv"] = Flag(canExportCsv);
        values[$"{prefix}:CsvExportsPerDay"] = Number(csvExportsPerDay);
        values[$"{prefix}:CanBulkExport"] = Flag(canBulkExport);
        values[$"{prefix}:CanUseWebhooks"] = Flag(canUseWebhooks);
        values[$"{prefix}:MaximumNotificationsPerChannelPerDay"] = Number(notificationsPerChannelPerDay);
        values[$"{prefix}:ApiTierName"] = apiTierName;
    }

    private static void AddApiTier(
        Dictionary<string, string?> values,
        string tierName,
        int requestsPerMinute,
        int requestsPerDay,
        int? historyDays,
        int hourlyHistoryDays,
        int maximumKeys)
    {
        var prefix = $"Api:Tiers:{tierName}";
        values[$"{prefix}:RequestsPerMinute"] = Number(requestsPerMinute);
        values[$"{prefix}:RequestsPerDay"] = Number(requestsPerDay);
        values[$"{prefix}:HistoryDays"] = historyDays is { } days ? Number(days) : null;
        values[$"{prefix}:HourlyHistoryDays"] = Number(hourlyHistoryDays);
        values[$"{prefix}:MaximumKeys"] = Number(maximumKeys);
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Decimal(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Flag(bool value) => value ? "true" : "false";
}
