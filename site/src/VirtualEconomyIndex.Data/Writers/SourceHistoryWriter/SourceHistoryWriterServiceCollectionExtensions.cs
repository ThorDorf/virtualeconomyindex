using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

public static class SourceHistoryWriterServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ISourceHistoryWriter"/> as scoped (task convention 8). It needs the <c>MySqlDataSource</c> that
    /// <c>AddDatabase</c> registers.
    /// </summary>
    public static IServiceCollection AddSourceHistoryWriter(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SourceHistoryWriterOptions>()
            .Bind(configuration.GetSection(SourceHistoryWriterOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<ISourceHistoryWriter, SourceHistoryWriter>();
        return services;
    }
}
