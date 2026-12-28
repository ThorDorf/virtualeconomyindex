using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>Registers the pages about the inventories of known players.</summary>
public sealed class FamousInventoriesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<FamousInventoriesOptions>()
            .Bind(configuration.GetSection(FamousInventoriesOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<FamousInventoryStore>();
        services.AddSingleton<FamousInventoryBoard>();
        services.AddHostedService<FamousInventoryRefresher>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, FamousInventoriesSitemapPathSource>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, FamousInventoriesNavigationEntryProvider>());
    }
}
