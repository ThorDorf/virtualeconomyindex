using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Metadata;

public static class SeoMetadataServiceCollectionExtensions
{
    public static IServiceCollection AddSeoMetadata(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SeoOptions>()
            .Bind(configuration.GetSection(SeoOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IAbsoluteUrlBuilder, AbsoluteUrlBuilder>();
        services.AddTransient<IStartupFilter, SeoPipelineStartupFilter>();
        return services;
    }
}
