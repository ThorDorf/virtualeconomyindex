using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2CaseIndex;

public static class VeiCs2CaseIndexServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="VeiCs2CaseIndexSelectionRule"/> and binds <c>Indexes:Definitions:cs2-case-index:Rule</c>. The definition
    /// itself is in <c>Worker.IndexVeiCs2CaseIndex.json</c>.
    /// </summary>
    public static IServiceCollection AddVeiCs2CaseIndex(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<VeiCs2CaseIndexRuleOptions>()
            .Bind(configuration.GetSection(VeiCs2CaseIndexRuleOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IIndexSelectionRule, VeiCs2CaseIndexSelectionRule>());
        return services;
    }
}
