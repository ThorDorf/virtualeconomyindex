using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// Registers the table codes. This type is also the marker of the resource file
/// <c>Resources/Features/Content/TableShortCodes/TableShortCodesModule.resx</c>.
/// </summary>
public sealed class TableShortCodesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddContentTableShortCodes(configuration);
    }
}
