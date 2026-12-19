using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

public static class CrawlerHitWriterServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ICrawlerHitWriter"/> as a singleton: the recorder that uses it is a singleton and the writer holds
    /// no state. It needs the <c>MySqlDataSource</c> that <c>AddDatabase</c> registers.
    /// </summary>
    public static IServiceCollection AddCrawlerHitWriter(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CrawlerHitWriterOptions>()
            .Bind(configuration.GetSection(CrawlerHitWriterOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<ICrawlerHitWriter, CrawlerHitWriter>();
        return services;
    }
}
