using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Links;

/// <summary>Registers the outbound marketplace link builder.</summary>
public sealed class LinksModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOutboundMarketplaceLinks();
    }
}
