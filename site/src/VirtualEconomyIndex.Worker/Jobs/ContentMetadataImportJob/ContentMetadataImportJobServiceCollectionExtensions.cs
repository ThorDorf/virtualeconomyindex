using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

public static class ContentMetadataImportJobServiceCollectionExtensions
{
    private const string MovedArticlesSection = "Learn:MovedArticles";

    public static IServiceCollection AddContentMetadataImportJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ContentMetadataImportJobOptions>()
            .Bind(configuration.GetSection(ContentMetadataImportJobOptions.SectionName))
            .Configure(options => options.MovedArticleSlugs = configuration.GetSection(MovedArticlesSection).GetChildren().Select(article => article.Key).ToHashSet(StringComparer.Ordinal))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddCacheInvalidationEventWriter();
        services.AddBackgroundJob<ContentMetadataImportJob>();
        return services;
    }
}
