using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>Which categories of the read model the hub and the footer link to.</summary>
public static class GameHubCategories
{
    private const int TopLevelDepth = 1;

    /// <summary>The top-level categories that hold at least one item and whose list page is served, in read-model order.</summary>
    public static async Task<IReadOnlyList<GameHubCategoryReadModel>> LinkableAsync(
        GameHubReadModel hub, IPageIndexStateResolver indexStates, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(hub);
        ArgumentNullException.ThrowIfNull(indexStates);

        var linkable = new List<GameHubCategoryReadModel>();
        foreach (var category in hub.Categories.Where(category => category.Depth == TopLevelDepth && category.ItemCount > 0 && !string.IsNullOrWhiteSpace(category.Name)))
        {
            // A Hidden list answers 404, so nothing may link to it.
            if (await indexStates.ResolveAsync(GameHubPaths.Category(hub.Game.Slug, category.Path), cancellationToken) != IndexState.Hidden)
            {
                linkable.Add(category);
            }
        }

        return linkable;
    }
}
