namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>watchlists</c> table (data model section 2.5 or 2.6).</summary>
public sealed class Watchlist
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long UserIdentifier { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public List<WatchlistItem> Items { get; set; } = [];
}
