using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>Registers the short code engine.</summary>
public sealed class ContentShortCodesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddContentShortCodes(configuration);
    }
}
