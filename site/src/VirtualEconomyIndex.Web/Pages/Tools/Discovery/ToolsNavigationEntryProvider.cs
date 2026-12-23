using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Discovery;

/// <summary>
/// The entry "Tools" among the pages of every game that has at least one registered tool (architecture section 2.3): the hub of
/// a game without tools answers 404 (TLS-005).
/// </summary>
public sealed class ToolsNavigationEntryProvider(IEnumerable<IToolDescriptor> descriptors) : INavigationEntryProvider
{
    private const int Order = 90;

    private readonly List<string> gameSlugs = descriptors.Select(descriptor => descriptor.GameSlug).Distinct(StringComparer.Ordinal).ToList();

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(
        [
            .. gameSlugs.Select(gameSlug => new NavigationEntry(
                NavigationArea.Game,
                ToolsNavigation.ToolsKey,
                typeof(ToolsNavigation),
                ToolsDiscoveryPaths.HubPath(gameSlug),
                Order,
                GameHubPaths.Hub(gameSlug))),
        ]);
}
