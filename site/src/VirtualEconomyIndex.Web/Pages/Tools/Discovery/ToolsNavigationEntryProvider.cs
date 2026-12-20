using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Discovery;

/// <summary>
/// The tools navigation: one header entry for the tools hub, and one footer entry per registered tool, placed under its
/// game's hub (architecture section 2.3).
/// </summary>
public sealed class ToolsNavigationEntryProvider(IEnumerable<IToolDescriptor> descriptors) : INavigationEntryProvider
{
    private const int HeaderOrder = 50;

    private readonly List<IToolDescriptor> allDescriptors = descriptors.ToList();

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        var entries = new List<NavigationEntry>
        {
            new(
                NavigationArea.Header,
                ToolsNavigation.ToolsKey,
                typeof(ToolsNavigation),
                ToolsDiscoveryPaths.HubPath(ToolsDiscoveryPaths.HeaderGameSlug),
                HeaderOrder,
                null),
        };
        entries.AddRange(allDescriptors.Select(descriptor => new NavigationEntry(
            NavigationArea.Footer,
            descriptor.TitleResourceKey,
            descriptor.ResourceType,
            ToolsDiscoveryPaths.ToolPagePath(descriptor),
            descriptor.Order,
            ToolsDiscoveryPaths.HubPath(descriptor.GameSlug))));
        return ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(entries);
    }
}
