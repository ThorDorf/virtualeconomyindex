using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

public static class IndexPageServiceCollectionExtensions
{
    /// <summary>Registers the options and builders of the index page (task WEB-040).</summary>
    public static IServiceCollection AddIndexesIndex(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<IndexPageOptions>()
            .Bind(configuration.GetSection(IndexPageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IndexChartDataFactory>();
        services.TryAddScoped<IndexPageBodyBuilder>();
        services.TryAddScoped<IndexTexts>();
        services.TryAddScoped<GearSetReader>();
        return services;
    }
}
