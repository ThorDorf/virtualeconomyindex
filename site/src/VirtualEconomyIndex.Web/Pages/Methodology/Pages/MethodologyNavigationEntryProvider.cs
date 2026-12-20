using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Methodology.Pages;

/// <summary>
/// The footer entry "Methodology" under the "Indexes" column (task WEB-012, navigation table of <c>docs/tasks/WEB-pages.md</c>),
/// supplied only while the hub's content file is served (<see cref="INavigationTargetAvailability"/>).
/// </summary>
public sealed class MethodologyNavigationEntryProvider(INavigationTargetAvailability availability) : INavigationEntryProvider
{
    /// <summary>The order of the entry inside its footer column.</summary>
    public const int FooterOrder = 20;

    private const string IndexesPath = "/indexes/";
    private const string FooterLabelResourceKey = "FooterMethodology";

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        if (!await availability.IsContentAvailableAsync(MethodologyPaths.Hub, cancellationToken))
        {
            return [];
        }

        return
        [
            new NavigationEntry(
                NavigationArea.Footer,
                FooterLabelResourceKey,
                typeof(MethodologyNavigationEntryProvider),
                MethodologyPaths.Hub,
                FooterOrder,
                IndexesPath),
        ];
    }
}
