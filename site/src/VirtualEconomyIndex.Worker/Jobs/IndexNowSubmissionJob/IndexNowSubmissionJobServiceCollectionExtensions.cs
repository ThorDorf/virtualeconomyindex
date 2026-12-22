using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;

public static class IndexNowSubmissionJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IndexNowSubmissionJob"/>, its store and the named client <c>IndexNow</c> (30-second timeout, no retry handler)
    /// and binds <c>IndexNow</c>. The schedule is <c>Jobs:IndexNowSubmissionJob</c>.
    /// </summary>
    public static IServiceCollection AddIndexNowSubmissionJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<IndexNowSubmissionJobOptions>()
            .Bind(configuration.GetSection(IndexNowSubmissionJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services
            .AddHttpClient(IndexNowSubmissionJobOptions.HttpClientName)
            .ConfigureHttpClient((provider, client) =>
                client.Timeout = TimeSpan.FromSeconds(provider.GetRequiredService<IOptions<IndexNowSubmissionJobOptions>>().Value.RequestTimeoutSeconds));
        services.TryAddScoped<IIndexNowSubmissionStore, IndexNowSubmissionStore>();
        services.AddBackgroundJob<IndexNowSubmissionJob>();
        return services;
    }
}
