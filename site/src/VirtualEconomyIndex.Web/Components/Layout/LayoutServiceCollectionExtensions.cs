using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.Layout;

public static class LayoutServiceCollectionExtensions
{
    /// <summary>Registers the per-request script registry, the catalogue of body-end partials and the localizer of <c>Resources/Shared.resx</c>.</summary>
    public static IServiceCollection AddLayout(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.TryAddSingleton<IStringLocalizer<Shared>, SharedStringLocalizer>();
        services.TryAddScoped<IPageScriptRegistry, PageScriptRegistry>();
        services.TryAddScoped<IPageStyleRegistry, PageStyleRegistry>();
        services.TryAddSingleton<BodyEndPartialCatalogue>();
        return services;
    }
}
