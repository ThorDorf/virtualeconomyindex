namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>Reads the merged navigation entries of every <see cref="INavigationEntryProvider"/> (architecture section 2.3).</summary>
public interface INavigationService
{
    /// <summary>Returns the entries of one area, sorted by <see cref="NavigationEntry.Order"/> then <see cref="NavigationEntry.Path"/> (ordinal). Empty when no provider supplies any.</summary>
    ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(NavigationArea area, CancellationToken cancellationToken);
}
