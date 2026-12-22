using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.Cs2ListedMarketCapitalisation;

public static class Cs2ListedMarketCapitalisationServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="Cs2ListedMarketCapitalisationValueProvider"/> and binds <c>Indexes:Definitions:cs2-market-capitalisation:Rule</c>. The definition
    /// itself is in <c>Worker.IndexCs2ListedMarketCapitalisation.json</c>.
    /// </summary>
    public static IServiceCollection AddCs2ListedMarketCapitalisation(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<Cs2ListedMarketCapitalisationOptions>()
            .Bind(configuration.GetSection(Cs2ListedMarketCapitalisationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IIndexDirectValueProvider, Cs2ListedMarketCapitalisationValueProvider>());
        return services;
    }
}
