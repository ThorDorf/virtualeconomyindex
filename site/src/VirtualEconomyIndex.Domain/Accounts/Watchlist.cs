namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>watchlists</c> table (data model section 2.5 or 2.6).</summary>
public sealed class Watchlist
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long UserIdentifier { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    /// <summary>Since when its owner gets an email when an item on the list moves a lot, or null while that is off.</summary>
    public DateTime? MoveEmailsSinceUtc { get; set; }

    /// <summary>When the last of those emails was written. It stays when they are switched off, so that switching on again brings no second one that day.</summary>
    public DateTime? LastMoveEmailAtUtc { get; set; }

    public List<WatchlistItem> Items { get; set; } = [];
}
