namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>The paths of the movers pages and of the pages they link to (decisions section 5).</summary>
public static class MoversPaths
{
    /// <summary>The list of indexes.</summary>
    public const string Indexes = "/indexes/";

    /// <summary>The game whose movers pages the footer links; also the parent path of those entries.</summary>
    public const string FooterGameHub = "/cs2/";

    /// <summary>The gainers page of a game.</summary>
    public static string Gainers(string gameSlug) => "/" + gameSlug + "/movers/gainers/";

    /// <summary>The losers page of a game.</summary>
    public static string Losers(string gameSlug) => "/" + gameSlug + "/movers/losers/";

    /// <summary>The page of one variant; the item page when the variant has no slug of its own.</summary>
    public static string Variant(string gameSlug, string itemSlug, string variantSlug) =>
        "/" + gameSlug + "/items/" + itemSlug + "/" + (variantSlug.Length == 0 ? string.Empty : variantSlug + "/");
}
