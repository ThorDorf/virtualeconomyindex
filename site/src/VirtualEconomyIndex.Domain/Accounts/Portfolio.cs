namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>portfolios</c> table (data model section 2.5 or 2.6).</summary>
public sealed class Portfolio
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long UserIdentifier { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DisplayCurrencyCode { get; set; } = string.Empty;

    public string? SteamIdentifier { get; set; }

    public short? GameIdentifier { get; set; }

    public long? LastInventoryImportIdentifier { get; set; }

    public DateTime? LastImportRequestedAtUtc { get; set; }

    public bool IsShareEnabled { get; set; }

    public string? ShareToken { get; set; }

    public bool IsSteamNameShown { get; set; }

    public string? ShareCardSnapshotJson { get; set; }

    public DateTime? ShareCardCreatedAtUtc { get; set; }

    public List<PortfolioHolding> Holdings { get; set; } = [];
}
