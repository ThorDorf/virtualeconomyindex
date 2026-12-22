using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.RouteMaps;

/// <summary>Registers the maps of the markets inside a game.</summary>
public sealed class RouteMapsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<RouteMapOptions>()
            .Bind(configuration.GetSection(RouteMapOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddTradeRouteQuery(configuration);
        services.TryAddScoped<RouteMapBuilder>();
    }
}
