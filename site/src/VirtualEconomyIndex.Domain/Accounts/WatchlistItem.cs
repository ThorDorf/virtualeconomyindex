namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>watchlist_items</c> table (data model section 2.5 or 2.6).</summary>
public sealed class WatchlistItem
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long WatchlistIdentifier { get; set; }

    public int? ItemIdentifier { get; set; }

    public int? VariantIdentifier { get; set; }

    public short? IndexIdentifier { get; set; }

    public DateTime AddedAtUtc { get; set; }

    public decimal? ValueWhenAdded { get; set; }

    public string? Note { get; set; }
}
