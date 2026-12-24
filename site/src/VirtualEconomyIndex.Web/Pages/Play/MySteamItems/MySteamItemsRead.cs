using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

public enum MySteamItemsState
{
    Reading,
    Done,
    PrivateInventory,
    NotFound,
    SteamUnavailable,
}

/// <summary>One profile that is being read or was read. It lives in memory only and is changed by the one reader.</summary>
public sealed class MySteamItemsRead(string token, SteamProfileReference profile, long number, DateTimeOffset now)
{
    public string Token => token;

    public SteamProfileReference Profile => profile;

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
    public string? SteamIdentifier { get; set; } = profile.SteamIdentifier;

    /// <summary>The pieces of each game read so far, in the order of the games.</summary>
    public IReadOnlyList<MySteamItemsGameRead> Games { get; set; } = [];

    /// <summary>The visitor asked for the other games too. Without it the reading ends at the first game with a price: every request counts against Steam's limit.</summary>
    public bool IsEveryGameWanted { get; set; }

    /// <summary>Steam stopped answering after the first game, so the others are missing.</summary>
    public bool IsIncomplete { get; set; }

    public MySteamItemsSummary? Summary { get; set; }
}

/// <summary>What was found in one game.</summary>
public sealed record MySteamItemsGameRead(string GameSlug, int PieceCount, IReadOnlyList<MySteamItemsItem> Items);
