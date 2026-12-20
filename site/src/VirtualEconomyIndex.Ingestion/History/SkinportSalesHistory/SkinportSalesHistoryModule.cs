using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Ingestion.History.SkinportSalesHistory;

/// <summary>Registers the Skinport sales history client when the host scans for feature modules.</summary>
public sealed class SkinportSalesHistoryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSkinportSalesHistoryClient(configuration);
    }
}
