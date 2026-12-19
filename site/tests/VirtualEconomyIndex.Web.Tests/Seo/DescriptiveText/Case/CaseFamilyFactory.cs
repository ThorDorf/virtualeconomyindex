using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.CaseFamilies;

/// <summary>Builds the case families and the data summary builder with the real resource files.</summary>
internal static class CaseFamilyFactory
{
    public static IReadOnlyList<ISentenceFamily<CaseSummaryFacts>> CreateFamilies()
    {
        return
        [
            new ExpectedValueFamily(),
            new ActiveSupplyFamily(),
            new RetiredSupplyFamily(),
            new ValueConcentrationFamily(),
            new CaseTrendFamily(),
            new CaseCheapestMarketplaceFamily(),
        ];
    }

    public static ServiceProvider CreateProvider() => new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddDescriptiveTextEngine(new ConfigurationBuilder().Build())
        .AddDescriptiveTextCase()
        .BuildServiceProvider();

    /// <summary>Every phrasing of <paramref name="family"/> as written in its resource file.</summary>
    public static IReadOnlyList<string> ReadPhrasings(ISentenceFamily<CaseSummaryFacts> family)
    {
        using var provider = CreateProvider();
        var localizer = provider.GetRequiredService<IStringLocalizerFactory>().Create(family.ResourceType);
        return family.PhrasingResourceKeys.Select(key => localizer[key].Value).ToList();
    }

    /// <summary>Facts for which every family applies except the retired supply (the case is in the active drop pool).</summary>
    public static CaseSummaryFacts CompleteFacts() => new(
        CaseName: "Revolution Case",
        CasePrice: 1.20m,
        ExpectedValue: 1.05m,
        ReturnPercent: 87.5m,
        IsInActiveDropPool: true,
        LeftDropPoolOn: null,
        ChangeSinceDropPoolExitPercent: null,
        ThirtyDayChangePercent: -4.2m,
        TopItemCount: 3,
        TopItemsValueSharePercent: 71.3m,
        TopItemName: "M4A4 | Temukau",
        TopItemValueSharePercent: 38.4m,
        MarketplaceCount: 4,
        CheapestMarketplaceName: "Skinport",
        LowestPrice: 1.10m,
        HighestPrice: 1.45m);
}
