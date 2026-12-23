using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.FloatRanges;

public sealed class FloatRangesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton<IToolDescriptor, FloatRangesToolDescriptor>();
        services.AddScoped<IToolHighlight, FloatRangesHighlight>();
    }
}
