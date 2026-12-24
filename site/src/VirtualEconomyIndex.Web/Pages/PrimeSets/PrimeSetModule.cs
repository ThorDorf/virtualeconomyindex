using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>Registers the page on when to sell a prime set and the links to it.</summary>
public sealed class PrimeSetModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PrimeSetOptions>()
            .Bind(configuration.GetSection(PrimeSetOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<PrimeSetPrices>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, PrimeSetGameSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, PrimeSetItemSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, PrimeSetSitemapPathSource>());
    }
}
