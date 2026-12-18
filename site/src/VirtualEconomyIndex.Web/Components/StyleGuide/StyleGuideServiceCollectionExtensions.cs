using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Components.StyleGuide;

public static class StyleGuideServiceCollectionExtensions
{
    /// <summary>Registers the style guide options and the catalogue of example partials found by file path.</summary>
    public static IServiceCollection AddStyleGuide(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<StyleGuideOptions>()
            .Bind(configuration.GetSection(StyleGuideOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<IStyleGuideExampleCatalogue, StyleGuideExampleCatalogue>();
        return services;
    }
}
