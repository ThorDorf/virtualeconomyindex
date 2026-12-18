using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

public static class VariantMatchingServiceCollectionExtensions
{
    public static IServiceCollection AddVariantMatching(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<VariantMatchingOptions>()
            .Bind(configuration.GetSection(VariantMatchingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<IVariantMatcher, VariantMatcher>();
        return services;
    }
}
