namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>
/// Supplies navigation entries for the header, game menu, footer and account menu (architecture section 2.3).
/// Register implementations as scoped services from the feature's own module. Never add to a central list.
/// </summary>
public interface INavigationEntryProvider
{
    ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken);
}
