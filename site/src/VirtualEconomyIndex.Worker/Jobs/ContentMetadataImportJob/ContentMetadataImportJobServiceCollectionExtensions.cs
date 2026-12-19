using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

public static class ContentMetadataImportJobServiceCollectionExtensions
{
    public static IServiceCollection AddContentMetadataImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ContentMetadataImportJobOptions>()
            .Bind(configuration.GetSection(ContentMetadataImportJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJob<ContentMetadataImportJob>();
        return services;
    }
}
