using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Seeding;

internal sealed record SampleMarketplace(
    short Identifier,
    string ConnectorName,
    string Name,
    string WebsiteUrl,
    MarketplaceType MarketplaceType);
