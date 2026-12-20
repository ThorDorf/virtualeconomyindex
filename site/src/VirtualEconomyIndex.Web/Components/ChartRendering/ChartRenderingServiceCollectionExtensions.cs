namespace VirtualEconomyIndex.Web.Components.ChartRendering;

public static class ChartRenderingServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ChartSummaryBuilder"/>; the renderer and the table builder are static.</summary>
    public static IServiceCollection AddChartRendering(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();
        services.AddSingleton<ChartSummaryBuilder>();
        return services;
    }
}
