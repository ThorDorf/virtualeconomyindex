using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

public static class VisitCounterWriterServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IVisitCounterWriter"/> as a scoped service. It needs the <c>MySqlDataSource</c> that
    /// <c>AddDatabase</c> registers.
    /// </summary>
    public static IServiceCollection AddVisitCounterWriter(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IVisitCounterWriter, VisitCounterWriter>();
        return services;
    }
}
