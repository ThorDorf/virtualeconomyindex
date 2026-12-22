using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Components.Navigation;

public static class NavigationServiceCollectionExtensions
{
    /// <summary>Registers the navigation service and the link target check. It registers no provider: each area adds its own <see cref="INavigationEntryProvider"/>.</summary>
    public static IServiceCollection AddNavigation(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<NavigationOptions>()
            .Bind(configuration.GetSection(NavigationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddMemoryCache();
        services.TryAddSingleton<INavigationService, NavigationService>();
        services.TryAddSingleton<INavigationTargetAvailability, NavigationTargetAvailability>();
        return services;
    }
}
