#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (DAT conventions, rule 1).
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Data.Writers;

public static class HourlyRollupWriterServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IHourlyRollupWriter"/> as scoped, and <see cref="TimeProvider.System"/> when no time provider
    /// is registered. The writer needs the singleton <c>MySqlDataSource</c> of <c>AddDatabase</c> and logging. Safe to call
    /// many times.
    /// </summary>
    public static IServiceCollection AddHourlyRollupWriter(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IHourlyRollupWriter, HourlyRollupWriter>();
        return services;
    }
}
