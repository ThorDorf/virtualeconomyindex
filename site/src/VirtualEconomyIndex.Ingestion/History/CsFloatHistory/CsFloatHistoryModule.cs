using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.History.CsFloatHistory;

/// <summary>Registers the CSFloat history graph client when the host scans for feature modules.</summary>
public sealed class CsFloatHistoryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCsFloatHistoryClient(configuration);
    }
}
