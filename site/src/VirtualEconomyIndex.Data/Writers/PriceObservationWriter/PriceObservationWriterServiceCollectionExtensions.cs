using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Writers;

public static class PriceObservationWriterServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IPriceObservationWriter"/> as scoped. It needs the singleton <c>MySqlDataSource</c> that
    /// <c>AddDatabase</c> registers.
    /// </summary>
    public static IServiceCollection AddPriceObservationWriter(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PriceObservationWriterOptions>()
            .Bind(configuration.GetSection(PriceObservationWriterOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IPriceObservationWriter, PriceObservationWriter>();
        return services;
    }
}
