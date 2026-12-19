using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition.Commands;

namespace VirtualEconomyIndex.Web.Seo.Indexation;

public static class IndexationServiceCollectionExtensions
{
    /// <summary>Registers the thresholds, <see cref="IIndexationCheckStore"/> and the <c>--seo-indexation-import</c> host command (rule S11).</summary>
    public static IServiceCollection AddSeoIndexation(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<IndexationDecisionOptions>()
            .Bind(configuration.GetSection(IndexationDecisionOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IIndexationCheckStore, IndexationCheckStore>();
        services.AddScoped<IHostCommand, IndexationImportHostCommand>();
        return services;
    }
}
