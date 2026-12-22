using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>Registers the "Higher or lower" game (WEB-060).</summary>
public sealed class HigherOrLowerModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHigherOrLower(configuration);
    }
}
