using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

public static class ObservationChangeWriterServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IObservationChangeWriter"/> as scoped and binds <see cref="ObservationChangeWriterOptions"/> from
    /// section <c>Ingestion</c>. It uses <c>IPriceObservationWriter</c> and <c>IMarketplaceListingSummaryWriter</c>, which
    /// their own modules in the Data project register.
    /// </summary>
    public static IServiceCollection AddObservationChangeWriter(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ObservationChangeWriterOptions>()
            .Bind(configuration.GetSection(ObservationChangeWriterOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<IObservationChangeWriter, ObservationChangeWriter>();
        return services;
    }
}
