using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;

/// <summary>One <c>Marketplaces:&lt;Name&gt;</c> section together with the switches of <c>Connectors:&lt;Name&gt;</c>.</summary>
internal sealed record MarketplaceDefinition(
    string ConnectorName,
    string Name,
    string Slug,
    string WebsiteUrl,
    MarketplaceType MarketplaceType,
    string QuoteCurrencyCode,
    bool IsEnabled,
    bool IsDisplayed,
    bool IncludesInReferencePrice,
    bool RequiresReferencePrice = false);
