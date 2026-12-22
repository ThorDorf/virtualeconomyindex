using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

public static class LinkGraphJobServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="LinkGraphJob"/>, its store and the named client <c>LinkGraph</c> (no redirects, no cookies, behind the
    /// token bucket <c>LinkGraph:RequestsPerSecond</c>) and binds <c>LinkGraph</c>. The schedule is <c>Jobs:LinkGraphJob</c>.
    /// </summary>
    public static IServiceCollection AddLinkGraphJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<LinkGraphJobOptions>()
            .Bind(configuration.GetSection(LinkGraphJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<LinkGraphCrawlerCredential>();
        services.TryAddSingleton<LinkGraphRateLimiter>();
        services.TryAddTransient<LinkGraphRateLimitHandler>();
        services
            .AddHttpClient(LinkGraphJobOptions.HttpClientName)
            .ConfigureHttpClient((provider, client) =>
                client.Timeout = TimeSpan.FromSeconds(provider.GetRequiredService<IOptions<LinkGraphJobOptions>>().Value.RequestTimeoutSeconds))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.All,
            })
            .AddHttpMessageHandler<LinkGraphRateLimitHandler>();
        services.TryAddScoped<LinkGraphCrawler>();
        services.TryAddScoped<LinkGraphStore>();
        services.AddBackgroundJob<LinkGraphJob>();
        return services;
    }
}
