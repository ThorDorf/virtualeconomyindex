using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Worker.DailySeriesImport;

public static class DailySeriesImportServiceCollectionExtensions
{
    /// <summary>Registers <see cref="DailySeriesImporter"/> and the named options <paramref name="importName"/>, from <c>DailySeriesImport:&lt;importName&gt;</c>.</summary>
    public static IServiceCollection AddDailySeriesImport(this IServiceCollection services, IConfiguration configuration, string importName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DailySeriesImportOptions>(importName)
            .Bind(configuration.GetSection("DailySeriesImport:" + importName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSourceHistoryWriter(configuration);
        services.TryAddScoped<DailySeriesImporter>();
        return services;
    }
}
