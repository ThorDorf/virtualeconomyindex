using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

public sealed class IndexationDashboardQueryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexationDashboardQuery(configuration);
    }
}
