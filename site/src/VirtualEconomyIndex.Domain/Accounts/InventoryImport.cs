namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>inventory_imports</c> table (data model section 2.5 or 2.6).</summary>
public sealed class InventoryImport
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string SteamIdentifier { get; set; } = string.Empty;

    public short GameIdentifier { get; set; }

    public long? UserIdentifier { get; set; }

    public long? PortfolioIdentifier { get; set; }

    public string ResultToken { get; set; } = string.Empty;

    public InventoryImportStatus Status { get; set; }

    public DateTime RequestedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public int? ItemCount { get; set; }

    public int? PricedItemCount { get; set; }

    public int? UnpricedItemCount { get; set; }

    public decimal? TotalValue { get; set; }

    public string? ResultJson { get; set; }

    public string? RequesterAddressHash { get; set; }

    public DateTime? ExpiresAtUtc { get; set; }
}
