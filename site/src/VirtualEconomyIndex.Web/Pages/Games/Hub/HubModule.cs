using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>Registers the game hub (task WEB-017).</summary>
public sealed class HubModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddGamesHub(configuration);
    }
}
