namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>A marketplace or price source, table <c>marketplaces</c> (data model section 2.2).</summary>
public class Marketplace
{
    public short Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string ConnectorName { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string WebsiteUrl { get; set; } = string.Empty;

    public MarketplaceType MarketplaceType { get; set; }

    public short QuoteCurrencyIdentifier { get; set; }

    public bool IsEnabled { get; set; }

    public bool IsDisplayed { get; set; }

    public bool IncludesInReferencePrice { get; set; }

    public bool AllowsApiRedistribution { get; set; }

    public PermissionStatus PermissionStatus { get; set; }

    public short SortOrder { get; set; }

    public Currency? QuoteCurrency { get; set; }
}
