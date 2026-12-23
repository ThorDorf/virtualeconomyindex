using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;
using VirtualEconomyIndex.Web.Pages.PriceHistory.Collecting;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>Registers the price history pages and the job that collects their prices; found by assembly scanning.</summary>
public sealed class PriceHistoryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services
            .AddOptions<PriceHistoryOptions>()
            .Bind(configuration.GetSection(PriceHistoryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<CollectedPricesStore>();
        services.TryAddSingleton<PriceHistoryReader>();
        services.AddBackgroundJob<PriceHistoryJob>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, PriceHistorySitemapPathSource>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, PriceHistoryNavigationEntryProvider>());
    }
}
