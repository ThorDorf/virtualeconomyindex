using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable IDE0130 // Convention 1: the namespace is the project name plus the area folder only.
namespace VirtualEconomyIndex.Data.Writers;

public static class MarketplaceListingSummaryWriterServiceCollectionExtensions
{
    public static IServiceCollection AddMarketplaceListingSummaryWriter(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<MarketplaceListingSummaryWriterOptions>()
            .Bind(configuration.GetSection(MarketplaceListingSummaryWriterOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<IMarketplaceListingSummaryWriter, MarketplaceListingSummaryWriter>();
        return services;
    }
}
