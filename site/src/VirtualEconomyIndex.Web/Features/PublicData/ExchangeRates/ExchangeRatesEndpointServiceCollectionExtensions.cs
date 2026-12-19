namespace VirtualEconomyIndex.Web.Features.PublicData.ExchangeRates;

public static class ExchangeRatesEndpointServiceCollectionExtensions
{
    public static IServiceCollection AddExchangeRatesEndpoint(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ExchangeRatesEndpointOptions>()
            .Bind(configuration.GetSection(ExchangeRatesEndpointOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
