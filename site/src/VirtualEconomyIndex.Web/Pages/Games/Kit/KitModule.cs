using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Games.Kit;

/// <summary>Registers the kit on the game hub (EXP-004).</summary>
public sealed class KitModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddGameKit(configuration);
    }
}
