namespace VirtualEconomyIndex.Web.Seo.Routing;

public static class RoutingServiceCollectionExtensions
{
    /// <summary>Registers the game slug cache, the <c>Routing</c> options and the <c>game</c> route constraint.</summary>
    public static IServiceCollection AddSeoRouting(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<RoutingOptions>()
            .Bind(configuration.GetSection(RoutingOptions.SectionName));
        services.AddSingleton<IGameSlugCache, GameSlugCache>();
        services.Configure<RouteOptions>(options => options.ConstraintMap["game"] = typeof(GameSlugRouteConstraint));
        return services;
    }
}
