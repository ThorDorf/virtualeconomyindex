using System.Net;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

public static class LaunchChecklistServiceCollectionExtensions
{
    /// <summary>
    /// Registers the checks in the order they run and the <c>--seo-launch-check</c> host command (rule S11). The checks use
    /// the services of the features they check, which their own modules register.
    /// </summary>
    public static IServiceCollection AddSeoLaunchChecklist(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<LaunchChecklistOptions>()
            .Bind(configuration.GetSection(LaunchChecklistOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddTransient<TooManyRequestsRetryHandler>();
        services
            .AddHttpClient(LaunchCheckHostCommand.HttpClientName, (provider, client) =>
            {
                // The timeout of HttpClient would include the waits after a 429, so it covers every attempt.
                var options = provider.GetRequiredService<IOptions<LaunchChecklistOptions>>().Value;
                client.Timeout = TimeSpan.FromSeconds(
                    ((options.MaximumRetriesAfterTooManyRequests + 1) * options.RequestTimeoutSeconds)
                    + (options.MaximumRetriesAfterTooManyRequests * options.MaximumRetryDelaySeconds));
                var userAgent = configuration["Ingestion:UserAgent"];
                if (!string.IsNullOrWhiteSpace(userAgent))
                {
                    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", userAgent);
                }
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.All,
            })
            .AddHttpMessageHandler<TooManyRequestsRetryHandler>();

        services.AddScoped<LaunchCheckRunSettings>();
        services.AddScoped<ILaunchCheck, HostRedirectCheck>();
        services.AddScoped<ILaunchCheck, NormalisationCheck>();
        services.AddScoped<ILaunchCheck, RobotsFileCheck>();
        services.AddScoped<ILaunchCheck, SitemapCheck>();
        services.AddScoped<ILaunchCheck, IndexNowKeyCheck>();
        services.AddScoped<ILaunchCheck, ConditionalRequestCheck>();
        services.AddScoped<ILaunchCheck, CacheAndCookieCheck>();
        services.AddScoped<ILaunchCheck, NotFoundCheck>();
        services.AddScoped<ILaunchCheck, HomeStructuredDataCheck>();
        services.AddScoped<IHostCommand, LaunchCheckHostCommand>();
        return services;
    }
}
