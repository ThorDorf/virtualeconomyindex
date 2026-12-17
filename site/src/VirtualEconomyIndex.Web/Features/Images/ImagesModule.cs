using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Registers the item image address provider.</summary>
public sealed class ImagesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddImages(configuration);
    }
}
