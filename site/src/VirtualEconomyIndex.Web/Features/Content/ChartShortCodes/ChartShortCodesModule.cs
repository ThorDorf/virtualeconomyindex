using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.ChartShortCodes;

/// <summary>
/// Registers the chart codes. This type is also the marker of the resource file
/// <c>Resources/Features/Content/ChartShortCodes/ChartShortCodesModule.resx</c>.
/// </summary>
public sealed class ChartShortCodesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddScoped<IShortCodeResolver, ChartShortCodeResolver>();
    }
}
