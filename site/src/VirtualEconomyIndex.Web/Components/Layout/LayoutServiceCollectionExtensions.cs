using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Components.Layout;

public static class LayoutServiceCollectionExtensions
{
    /// <summary>Registers the default page head renderer (replaceable) the per-request script registry and the catalogue of body-end partials.</summary>
    public static IServiceCollection AddLayout(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.TryAddScoped<IPageHeadRenderer, DefaultPageHeadRenderer>();
        services.TryAddScoped<IPageScriptRegistry, PageScriptRegistry>();
        services.TryAddSingleton<BodyEndPartialCatalogue>();
        return services;
    }
}
