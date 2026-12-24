using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>Registers what every address of the data interface shares (tasks API-001 to API-003 and API-004 to API-008).</summary>
public sealed class ApiModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPublicApi(configuration);
    }
}
