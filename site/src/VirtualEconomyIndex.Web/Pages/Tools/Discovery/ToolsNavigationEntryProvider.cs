using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Discovery;

/// <summary>
/// The entry "Tools" of the bar, and its page in every released game that has a tool (architecture section 2.3). When the database cannot
/// be read there are no entries, so that pages which need no database still render.
/// </summary>
public sealed partial class ToolsNavigationEntryProvider(
    IEnumerable<IToolDescriptor> descriptors,
    IGameListQuery gameListQuery,
    ILogger<ToolsNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const int Order = 90;
    private const int HeaderOrder = 40;
    private const string FooterColumnPath = "/indexes/";

    private readonly List<IToolDescriptor> allDescriptors = descriptors.ToList();

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var released = await ToolsDiscoveryPaths.ReleasedAsync(allDescriptors, gameListQuery, cancellationToken);
            if (released.Count == 0)
            {
                return [];
            }

            return
            [
                new NavigationEntry(NavigationArea.Header, ToolsNavigation.ToolsKey, typeof(ToolsNavigation), ToolsDiscoveryPaths.OverviewPath, HeaderOrder, null) { Icon = IconNames.Calculator },
                new NavigationEntry(NavigationArea.Footer, ToolsNavigation.ToolsKey, typeof(ToolsNavigation), ToolsDiscoveryPaths.OverviewPath, HeaderOrder, FooterColumnPath),
                .. released.Select(descriptor => descriptor.GameSlug).Distinct(StringComparer.Ordinal).Select(gameSlug => new NavigationEntry(
                    NavigationArea.Game,
                    ToolsNavigation.ToolsKey,
                    typeof(ToolsNavigation),
                    ToolsDiscoveryPaths.HubPath(gameSlug),
                    Order,
                    GameHubPaths.Hub(gameSlug)) { InPlaceOf = ToolsDiscoveryPaths.OverviewPath }),
            ];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogReadFailed(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The tools navigation could not be read; the pages of a game show no tools.")]
    private partial void LogReadFailed(Exception exception);
}
