using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.FigureShortCodes;

/// <summary>
/// Registers the figure codes. This type is also the marker of the resource file
/// <c>Resources/Features/Content/FigureShortCodes/FigureShortCodesModule.resx</c>.
/// </summary>
public sealed class FigureShortCodesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddScoped<IShortCodeResolver, FigureShortCodeResolver>();
    }
}
