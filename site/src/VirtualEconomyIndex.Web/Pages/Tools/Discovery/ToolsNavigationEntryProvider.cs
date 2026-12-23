using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Discovery;

/// <summary>
/// The tools navigation: one header entry per released game with tools, to its overview, and one footer entry per tool, under the
/// overview of its game (architecture section 2.3). The menus of a page of no game show those of the header game only. When the
/// database cannot be read there are no entries, so that pages which need no database still render.
/// </summary>
public sealed partial class ToolsNavigationEntryProvider(
    IEnumerable<IToolDescriptor> descriptors,
    IGameListQuery gameListQuery,
    ILogger<ToolsNavigationEntryProvider> logger) : INavigationEntryProvider
{
    private const int HeaderOrder = 50;

    private readonly List<IToolDescriptor> allDescriptors = descriptors.ToList();

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var released = await ToolsDiscoveryPaths.ReleasedAsync(allDescriptors, gameListQuery, cancellationToken);
            return
            [
                .. released.Select(descriptor => descriptor.GameSlug).Distinct(StringComparer.Ordinal).Select(gameSlug => new NavigationEntry(
                    NavigationArea.Header,
                    ToolsNavigation.ToolsKey,
                    typeof(ToolsNavigation),
                    ToolsDiscoveryPaths.HubPath(gameSlug),
                    HeaderOrder,
                    null)
                { IsOnlyInItsGame = gameSlug != ToolsDiscoveryPaths.HeaderGameSlug }),
                .. released.Select(descriptor => new NavigationEntry(
                    NavigationArea.Footer,
                    descriptor.TitleResourceKey,
                    descriptor.ResourceType,
                    ToolsDiscoveryPaths.ToolPagePath(descriptor),
                    descriptor.Order,
                    ToolsDiscoveryPaths.HubPath(descriptor.GameSlug))
                { IsOnlyInItsGame = descriptor.GameSlug != ToolsDiscoveryPaths.HeaderGameSlug }),
            ];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogReadFailed(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The tools navigation could not be read; the header and footer show no tools.")]
    private partial void LogReadFailed(Exception exception);
}
