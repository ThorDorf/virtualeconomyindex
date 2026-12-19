using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>Registers the chart summary builder; found by assembly scanning, so no central list is edited.</summary>
public sealed class ChartRenderingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddChartRendering();
    }
}
