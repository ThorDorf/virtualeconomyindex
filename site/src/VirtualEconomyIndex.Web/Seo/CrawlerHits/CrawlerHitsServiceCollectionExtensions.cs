using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Seo.Crawlers;
using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

public static class CrawlerHitsServiceCollectionExtensions
{
    /// <summary>The configuration value sent as the <c>User-Agent</c> of the address-range downloads.</summary>
    public const string UserAgentConfigurationKey = "Ingestion:UserAgent";

    /// <summary>
    /// Registers the crawler hit recorder (decision SEO-8), and nothing at all when <c>CrawlerLogs:Recorder:Enabled</c> is
    /// false. The writer <c>ICrawlerHitWriter</c> is registered by the Data project (DAT-087).
    /// </summary>
    public static IServiceCollection AddSeoCrawlerHits(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(CrawlerHitRecorderOptions.SectionName);
        var bound = new CrawlerHitRecorderOptions();
        section.Bind(bound);
        if (!bound.Enabled)
        {
            return services;
        }

        services.AddSeoCrawlers(configuration);
        services
            .AddOptions<CrawlerHitRecorderOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<CrawlerHitQueue>();
        services.TryAddSingleton<CrawlerVerificationCache>();
        services.TryAddSingleton<ICrawlerDnsResolver, SystemCrawlerDnsResolver>();
        services.TryAddSingleton<ReverseDnsCrawlerVerification>();
        services.TryAddSingleton<AddressRangeCrawlerVerification>();
        services.TryAddSingleton<ICrawlerVerifier, CrawlerVerifier>();
        services.TryAddSingleton<CrawlerHitFlusher>();
        services.AddHttpClient(AddressRangeCrawlerVerification.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(bound.AddressRangesDownloadTimeoutSeconds);
            var userAgent = configuration[UserAgentConfigurationKey];
            if (!string.IsNullOrWhiteSpace(userAgent))
            {
                client.DefaultRequestHeaders.TryAddWithoutValidation(HeaderNames.UserAgent, userAgent);
            }
        });
        services.AddSingleton<ISeoMiddlewareRegistration, CrawlerHitRecorderMiddlewareRegistration>();
        return services;
    }
}
