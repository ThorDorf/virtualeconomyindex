using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Games.Outfit;

/// <summary>Registers the heroes' sets on the game hub (EXP-004).</summary>
public sealed class OutfitModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHeroOutfits(configuration);
    }
}
