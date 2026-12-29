using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>Registers the Roblox pages, their prices and the job that reads them.</summary>
public sealed class RobloxModule : IFeatureModule
{
    private const string UserAgentConfigurationKey = "Ingestion:UserAgent";

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services
            .AddOptions<RobloxOptions>()
            .Bind(configuration.GetSection(RobloxOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddHttpClient(RobloxClient.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
            if (configuration[UserAgentConfigurationKey] is { Length: > 0 } userAgent)
            {
                client.DefaultRequestHeaders.TryAddWithoutValidation(HeaderNames.UserAgent, userAgent);
            }
        }).RemoveAllLoggers();
        services.TryAddSingleton<RobloxClient>();
        services.TryAddSingleton<RobloxPriceStore>();
        services.AddBackgroundJob<RobloxPriceJob>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, RobloxNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, RobloxSitemapPathSource>());
    }
}
