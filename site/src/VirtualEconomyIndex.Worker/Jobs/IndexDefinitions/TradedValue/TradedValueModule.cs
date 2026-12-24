using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.TradedValue;

/// <summary>Registers <see cref="TradedValueSelectionRule"/>; found by assembly scanning.</summary>
public sealed class TradedValueModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IIndexSelectionRule, TradedValueSelectionRule>());
    }
}
