using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Containers.List;

/// <summary>Registers the case list page (task WEB-026).</summary>
public sealed class CaseListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<ContainerPagesOptions>()
            .Bind(configuration.GetSection(ContainerPagesOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IndexChartDataFactory>();
        services.AddContainerListQuery(configuration);
        services.AddScoped<INavigationEntryProvider, CasesNavigationEntryProvider>();
        services.AddScoped<IStaticSitemapPathSource, CasesStaticSitemapPathSource>();
    }
}
