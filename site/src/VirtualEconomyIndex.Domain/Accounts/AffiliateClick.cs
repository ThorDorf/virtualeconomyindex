namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>affiliate_clicks</c> table (data model section 2.5 or 2.6).</summary>
public sealed class AffiliateClick
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ClickedAtUtc { get; set; }

    public short MarketplaceIdentifier { get; set; }

    public int? VariantIdentifier { get; set; }

    public string PageType { get; set; } = string.Empty;

    public string Placement { get; set; } = string.Empty;

    public bool IsAffiliateLink { get; set; }

    public string AddressHash { get; set; } = string.Empty;

    public string? CountryCode { get; set; }

    public DeviceClass DeviceClass { get; set; }
}
