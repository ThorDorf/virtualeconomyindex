using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

#pragma warning disable IDE0130 // Convention 1: the namespace is the project name plus the area folder only.
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>Registers the marketplace listing summary writer; found by assembly scanning (architecture section 2.3).</summary>
public sealed class MarketplaceListingSummaryWriterModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddMarketplaceListingSummaryWriter(configuration);
    }
}
