using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>Which categories of the read model the hub and the footer link to.</summary>
public static class GameHubCategories
{
    private const int TopLevelDepth = 1;

    /// <summary>The top-level categories that hold at least one item, in read-model order.</summary>
    public static IEnumerable<GameHubCategoryReadModel> Linkable(GameHubReadModel hub)
    {
        ArgumentNullException.ThrowIfNull(hub);
        return hub.Categories.Where(category => category.Depth == TopLevelDepth && category.ItemCount > 0);
    }
}
