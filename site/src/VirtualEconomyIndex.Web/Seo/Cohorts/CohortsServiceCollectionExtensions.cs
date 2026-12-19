using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition.Commands;

namespace VirtualEconomyIndex.Web.Seo.Cohorts;

public static class CohortsServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ICohortStore"/> and the <c>--seo-cohorts</c> host command, both scoped (rule S11).</summary>
    public static IServiceCollection AddSeoCohorts(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICohortStore, CohortStore>();
        services.AddScoped<IHostCommand, CohortsHostCommand>();
        return services;
    }
}
