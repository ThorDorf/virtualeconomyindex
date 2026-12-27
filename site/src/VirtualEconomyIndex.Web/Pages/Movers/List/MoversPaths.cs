using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>The paths of the movers pages and of the pages they link to (decisions section 5).</summary>
public static class MoversPaths
{
    /// <summary>The gainers page of a game.</summary>
    public static string Gainers(string gameSlug) => "/" + gameSlug + "/movers/gainers/";

    /// <summary>The losers page of a game.</summary>
    public static string Losers(string gameSlug) => "/" + gameSlug + "/movers/losers/";

    /// <summary>The page of a mover: the version that moved, over the period in which it moved.</summary>
    public static string Mover(string gameSlug, MoversRowReadModel row, string windowKey)
    {
        ArgumentNullException.ThrowIfNull(row);
        return ItemPageBodyBuilder.VersionPath(row.ContainerUrlPath ?? ItemPageBodyBuilder.ItemPath(gameSlug, row.ItemSlug), row.VariantLabel, row.VariantSlug, windowKey);
    }
}
