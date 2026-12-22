using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.ServedLinks;

public sealed class ServedLinksModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) =>
        services.AddServedLinks();
}
