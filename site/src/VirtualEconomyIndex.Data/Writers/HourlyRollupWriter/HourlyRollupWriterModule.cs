#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (DAT conventions, rule 1).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Writers;

public sealed class HourlyRollupWriterModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHourlyRollupWriter();
    }
}
