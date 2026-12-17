using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.Layout;

public static class LayoutServiceCollectionExtensions
{
    /// <summary>Registers the default page head renderer (replaceable), the per-request script registry, the catalogue of body-end partials and the localizer of <c>Resources/Shared.resx</c>.</summary>
    public static IServiceCollection AddLayout(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.TryAddSingleton<IStringLocalizer<Shared>, SharedStringLocalizer>();
        services.TryAddScoped<IPageHeadRenderer, DefaultPageHeadRenderer>();
        services.TryAddScoped<IPageScriptRegistry, PageScriptRegistry>();
        services.TryAddSingleton<BodyEndPartialCatalogue>();
        return services;
    }
}
