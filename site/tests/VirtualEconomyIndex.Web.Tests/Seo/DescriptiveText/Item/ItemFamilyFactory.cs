using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Item;

/// <summary>Builds the item families and the data summary builder with the real resource files and the real configuration fragment.</summary>
internal static class ItemFamilyFactory
{
    public static ItemSummaryOptions Options { get; } = LoadOptions();

    public static IReadOnlyList<ISentenceFamily<ItemSummaryFacts>> CreateFamilies()
    {
        var options = Microsoft.Extensions.Options.Options.Create(Options);
        return
        [
            new TrendFamily(options),
            new FlatTrendFamily(options),
            new CheapestMarketplaceFamily(),
            new PositionInCollectionFamily(options),
            new LiquidityFamily(),
            new HistoryRangeFamily(options),
        ];
    }

    public static ServiceProvider CreateProvider() => new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddDescriptiveTextEngine(LoadConfiguration())
        .AddDescriptiveTextItem(LoadConfiguration())
        .BuildServiceProvider();

    /// <summary>Every phrasing of <paramref name="family"/> as written in its resource file.</summary>
    public static IReadOnlyList<string> ReadPhrasings(ISentenceFamily<ItemSummaryFacts> family)
    {
        using var provider = CreateProvider();
        var localizer = provider.GetRequiredService<IStringLocalizerFactory>().Create(family.ResourceType);
        return family.PhrasingResourceKeys.Select(key => localizer[key].Value).ToList();
    }

    /// <summary>Facts for which every family applies, except the flat trend (the change is a rise of 12.5 percent).</summary>
    public static ItemSummaryFacts CompleteFacts() => new(
        ItemName: "AK-47 | Redline",
        WeaponName: "AK-47",
        CurrentPrice: 45.00m,
        PriceThirtyDaysAgo: 40.00m,
        ThirtyDayChangePercent: 12.5m,
        MarketplaceCount: 4,
        CheapestMarketplaceName: "Skinport",
        LowestPrice: 41.20m,
        DearestMarketplaceName: "Steam Community Market",
        HighestPrice: 52.30m,
        CollectionName: "The Phoenix Collection",
        RankInCollection: 3,
        CollectionPricedItemCount: 12,
        CollectionMedianPrice: 18.00m,
        UnitsSoldSevenDays: 1250,
        VolumeTopPercent: 5.0m,
        HistoryDays: 90,
        HistoryLowPrice: 36.10m,
        HistoryHighPrice: 49.80m);

    private static IConfiguration LoadConfiguration() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.SeoDescriptiveTextItem.json"), optional: false)
        .Build();

    private static ItemSummaryOptions LoadOptions() =>
        LoadConfiguration().GetSection(ItemSummaryOptions.SectionName).Get<ItemSummaryOptions>()
        ?? throw new InvalidOperationException("The configuration fragment has no DescriptiveText:Item section.");
}
