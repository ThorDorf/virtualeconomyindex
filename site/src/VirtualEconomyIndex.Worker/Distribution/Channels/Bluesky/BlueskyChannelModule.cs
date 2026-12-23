using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.Bluesky;

/// <summary>Registers the channel; found by assembly scanning.</summary>
public sealed class BlueskyChannelModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services
            .AddOptions<BlueskyChannelOptions>()
            .Bind(configuration.GetSection(BlueskyChannelOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddDistributionChannel<BlueskyChannelAdapter>(BlueskyChannelAdapter.Name);
    }
}
