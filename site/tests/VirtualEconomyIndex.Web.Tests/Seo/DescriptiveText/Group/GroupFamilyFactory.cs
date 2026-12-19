using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Group;

/// <summary>Builds the group families and the data summary builder with the real resource files.</summary>
internal static class GroupFamilyFactory
{
    public static GroupSummaryOptions Options { get; } = LoadOptions();

    public static IReadOnlyList<ISentenceFamily<GroupSummaryFacts>> CreateFamilies()
    {
        var options = Microsoft.Extensions.Options.Options.Create(Options);
        return
        [
            new GroupSizeFamily(),
            new GroupRangeFamily(),
            new GroupTrendFamily(options),
            new GroupFlatTrendFamily(options),
        ];
    }

    public static ServiceProvider CreateProvider() => new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddDescriptiveTextEngine(new ConfigurationBuilder().Build())
        .AddDescriptiveTextGroup(LoadConfiguration())
        .BuildServiceProvider();

    /// <summary>Every phrasing of <paramref name="family"/> as written in its resource file.</summary>
    public static IReadOnlyList<string> ReadPhrasings(ISentenceFamily<GroupSummaryFacts> family)
    {
        using var provider = CreateProvider();
        var localizer = provider.GetRequiredService<IStringLocalizerFactory>().Create(family.ResourceType);
        return family.PhrasingResourceKeys.Select(key => localizer[key].Value).ToList();
    }

    public static GroupSummaryFacts CompleteFacts() => new(
        GroupName: "The Phoenix Collection",
        PricedItemCount: 12,
        MedianPrice: 18.00m,
        CheapestItemName: "P250 | Sand Dune",
        CheapestItemPrice: 0.12m,
        DearestItemName: "AK-47 | Redline",
        DearestItemPrice: 45.00m,
        ThirtyDayMedianChangePercent: 6.4m);

    private static IConfiguration LoadConfiguration() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.SeoDescriptiveTextGroup.json"), optional: false)
        .Build();

    private static GroupSummaryOptions LoadOptions() =>
        LoadConfiguration().GetSection(GroupSummaryOptions.SectionName).Get<GroupSummaryOptions>()
        ?? throw new InvalidOperationException("The configuration fragment has no DescriptiveText:Group section.");
}
