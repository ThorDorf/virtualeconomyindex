using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>Registers the retention deleter when the host scans for feature modules.</summary>
public sealed class RetentionDeleterModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddRetentionDeleter();
    }
}
