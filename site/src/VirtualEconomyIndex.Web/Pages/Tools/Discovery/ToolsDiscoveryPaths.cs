using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Discovery;

/// <summary>The site-relative paths of the tools hub and of tool pages, shared by the sitemap section and the navigation.</summary>
public static class ToolsDiscoveryPaths
{
    /// <summary>The game whose tools stand in the menus of a page of no game.</summary>
    public const string HeaderGameSlug = "cs2";

    /// <summary>The tools hub of one game, for example <c>/cs2/tools/</c>.</summary>
    public static string HubPath(string gameSlug)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);

        return $"/{gameSlug}/tools/";
    }

    /// <summary>The page of one tool, for example <c>/cs2/tools/steam-fee-calculator/</c>.</summary>
    public static string ToolPagePath(IToolDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        return $"{HubPath(descriptor.GameSlug)}{descriptor.ToolSlug}/";
    }

    /// <summary>The tools of released games; the pages of the others answer 404.</summary>
    internal static async Task<IReadOnlyList<IToolDescriptor>> ReleasedAsync(IReadOnlyList<IToolDescriptor> descriptors, IGameListQuery gameListQuery, CancellationToken cancellationToken)
    {
        if (descriptors.Count == 0)
        {
            return [];
        }

        var games = (await gameListQuery.GetAsync(cancellationToken)).Games.Select(game => game.Slug).ToHashSet(StringComparer.Ordinal);
        return [.. descriptors.Where(descriptor => games.Contains(descriptor.GameSlug))];
    }
}
