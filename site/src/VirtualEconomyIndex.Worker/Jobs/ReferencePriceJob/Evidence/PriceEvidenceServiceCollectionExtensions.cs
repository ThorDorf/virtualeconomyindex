using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

public static class PriceEvidenceServiceCollectionExtensions
{
    /// <summary>Registers <see cref="PriceEvidenceFilter"/> and binds <c>PriceEvidence</c>.</summary>
    public static IServiceCollection AddPriceEvidence(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PriceEvidenceOptions>()
            .Bind(configuration.GetSection(PriceEvidenceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<IPriceEvidenceStore, PriceEvidenceStore>();
        services.TryAddScoped<PriceEvidenceFilter>();
        return services;
    }
}
