using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Features.ServedLinks;

public static class ServedLinksServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ServedPages"/>, which <see cref="ServedLinkTagHelper"/> asks.</summary>
    public static IServiceCollection AddServedLinks(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ServedPages>();
        return services;
    }
}
