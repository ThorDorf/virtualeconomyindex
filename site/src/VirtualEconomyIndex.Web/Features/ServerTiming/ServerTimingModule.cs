using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.ServerTiming;

public sealed class ServerTimingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) =>
        services.AddTransient<IStartupFilter, ServerTimingStartupFilter>();
}
