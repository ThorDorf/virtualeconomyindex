using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

public enum MySteamItemsState
{
    Reading,
    Done,
    PrivateInventory,
    NotFound,
    SteamUnavailable,

    /// <summary>Not read by us: too many are waiting.</summary>
    LineFull,
}

/// <summary>One profile that is being read or was read, or the inventories a visitor brought along. It lives in memory only and is changed by the one reader.</summary>
public sealed class MySteamItemsRead(string token, SteamProfileReference? profile, long number, DateTimeOffset now)
{
    public string Token => token;

    /// <summary>Null when the visitor brought the items along.</summary>
    public SteamProfileReference? Profile => profile;

    /// <summary>Who came first is read first.</summary>
    public long Number => number;

    /// <summary>When it is forgotten; counted again from the moment the picture is ready.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>When the page of the visitor last asked. Nobody is read who has left.</summary>
    public DateTimeOffset LastSeenAt { get; set; } = now;

    /// <summary>How often Steam refused while this one was read.</summary>
    public int Refusals { get; set; }

    public MySteamItemsState State { get; set; } = MySteamItemsState.Reading;

    /// <summary>The 17 digits, once they are known.</summary>
    public string? SteamIdentifier { get; set; } = profile?.SteamIdentifier;

    /// <summary>The games the player has items of, once Steam has said so; one request each.</summary>
    public IReadOnlyList<string>? GameSlugs { get; set; }

    /// <summary>The pieces of each game read so far, in the order of the games.</summary>
    public IReadOnlyList<MySteamItemsGameRead> Games { get; set; } = [];

    /// <summary>Not everything was read: Steam stopped answering, or an inventory is larger than one page of text.</summary>
    public bool IsIncomplete { get; set; }

    public MySteamItemsSummary? Summary { get; set; }
}

/// <summary>What was found in one game.</summary>
public sealed record MySteamItemsGameRead(string GameSlug, IReadOnlyList<MySteamItemsItem> Items);
