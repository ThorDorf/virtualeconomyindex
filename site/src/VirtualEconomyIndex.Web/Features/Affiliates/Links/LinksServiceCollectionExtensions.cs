using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Links;

public static class LinksServiceCollectionExtensions
{
    /// <summary>Registers the outbound link builder. It reads the options bound by the Destinations feature (<c>Marketplaces</c> section).</summary>
    public static IServiceCollection AddOutboundMarketplaceLinks(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();
        services.TryAddSingleton<IOutboundMarketplaceLinkBuilder, OutboundMarketplaceLinkBuilder>();
        return services;
    }
}
