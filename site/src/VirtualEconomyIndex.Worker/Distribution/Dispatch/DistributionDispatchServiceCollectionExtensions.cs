using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.Dispatch;

public static class DistributionDispatchServiceCollectionExtensions
{
    internal const string TargetPageClientName = "DistributionTargetPage";

    public static IServiceCollection AddDistributionDispatch(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddHttpClient(TargetPageClientName).ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddBackgroundJob<DistributionDispatchJob>();
        return services;
    }

    /// <summary>
    /// Registers a channel with its own named client. The client does not repeat a request by itself, because a repeated
    /// post is a second post; <see cref="DistributionDispatchJob"/> decides what is tried again.
    /// </summary>
    public static IServiceCollection AddDistributionChannel<TAdapter>(this IServiceCollection services, string channelName)
        where TAdapter : class, IDistributionChannelAdapter
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(channelName);
        // The addresses of Telegram and of a Discord webhook hold their secret, so no call is logged.
        services.AddHttpClient(HttpClientNameOf(channelName)).ConfigureHttpClient((provider, client) =>
        {
            client.Timeout = TimeSpan.FromSeconds(provider.GetRequiredService<IOptions<DistributionOptions>>().Value.Limits.RequestTimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/about/)");
        }).RemoveAllLoggers();
        services.AddScoped<IDistributionChannelAdapter, TAdapter>();
        return services;
    }

    internal static string HttpClientNameOf(string channelName) => "Distribution" + channelName;
}
