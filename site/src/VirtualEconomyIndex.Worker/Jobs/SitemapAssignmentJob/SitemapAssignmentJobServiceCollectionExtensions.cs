using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

public static class SitemapAssignmentJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="SitemapAssignmentJob"/> and its store and binds <c>Sitemaps</c>. The schedule is <c>Jobs:SitemapAssignmentJob</c>.</summary>
    public static IServiceCollection AddSitemapAssignmentJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SitemapAssignmentJobOptions>()
            .Bind(configuration.GetSection(SitemapAssignmentJobOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.FindSectionProblem() is null, "Sitemaps:Sections, ContentSections and DefaultContentSection are incomplete or malformed.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddCacheInvalidationEventWriter();
        services.TryAddScoped<ISitemapAssignmentStore, SitemapAssignmentStore>();
        services.AddBackgroundJob<SitemapAssignmentJob>();
        return services;
    }
}
