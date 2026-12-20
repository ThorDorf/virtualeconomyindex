using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2100;

public static class VeiCs2100ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="VeiCs2100SelectionRule"/> (scoped, as an <see cref="IIndexSelectionRule"/>) and its store, and binds
    /// <c>Indexes:Definitions:cs2-100:Rule</c>. The definition itself is in <c>Worker.IndexVeiCs2100.json</c>.
    /// </summary>
    public static IServiceCollection AddVeiCs2100(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<VeiCs2100RuleOptions>()
            .Bind(configuration.GetSection(VeiCs2100RuleOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddScoped<IVeiCs2100Store, VeiCs2100Store>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IIndexSelectionRule, VeiCs2100SelectionRule>());
        return services;
    }
}
