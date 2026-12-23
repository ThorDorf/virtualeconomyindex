using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.ItemTileShortCodes;

/// <summary>
/// Registers the item tile codes. This type is also the marker of the resource file
/// <c>Resources/Features/Content/ItemTileShortCodes/ItemTileShortCodesModule.resx</c>.
/// </summary>
public sealed class ItemTileShortCodesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<ItemTileShortCodeOptions>()
            .Bind(configuration.GetSection(ItemTileShortCodeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<IShortCodeResolver, ItemTileShortCodeResolver>();
    }
}
