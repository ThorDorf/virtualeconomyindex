using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

public static class ListServiceCollectionExtensions
{
    /// <summary>Registers the text, the options and the footer entries of the movers pages.</summary>
    public static IServiceCollection AddMoversList(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services
            .AddOptions<MoversListOptions>()
            .Bind(configuration.GetSection(MoversListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, MoversNavigationEntryProvider>());
        return services;
    }
}
