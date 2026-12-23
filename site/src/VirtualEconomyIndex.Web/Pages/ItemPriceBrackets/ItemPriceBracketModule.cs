using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>Registers the lists within a budget, their links on the start page of the game and their place in the sitemap.</summary>
public sealed class ItemPriceBracketModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemPriceBracketOptions>()
            .Bind(configuration.GetSection(ItemPriceBracketOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.Configure<RouteOptions>(options => options.ConstraintMap[ItemPriceBracketRouteConstraint.Name] = typeof(ItemPriceBracketRouteConstraint));
        services.TryAddScoped<ItemPriceBracketReader>();
        services.TryAddScoped<ItemPriceBracketNames>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, ItemPriceBracketsSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, ItemPriceBracketSitemapPathSource>());
    }
}
