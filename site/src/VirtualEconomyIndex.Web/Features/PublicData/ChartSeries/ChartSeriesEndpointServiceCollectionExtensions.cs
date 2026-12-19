namespace VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

public static class ChartSeriesEndpointServiceCollectionExtensions
{
    public static IServiceCollection AddChartSeriesEndpoint(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ChartSeriesOptions>()
            .Bind(configuration.GetSection(ChartSeriesOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
