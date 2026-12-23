namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>The paths of the movers pages and of the pages they link to (decisions section 5).</summary>
public static class MoversPaths
{
    /// <summary>The list of indexes.</summary>
    public const string Indexes = "/indexes/";

    /// <summary>The gainers page of a game.</summary>
    public static string Gainers(string gameSlug) => "/" + gameSlug + "/movers/gainers/";

    /// <summary>The losers page of a game.</summary>
    public static string Losers(string gameSlug) => "/" + gameSlug + "/movers/losers/";

    /// <summary>The item page of a mover; most variants have no page of their own yet.</summary>
    public static string Item(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";
}
