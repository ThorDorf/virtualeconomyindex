using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>
/// Resolves every <see cref="INavigationEntryProvider"/> from a new scope, merges their entries, sorts them by
/// <see cref="NavigationEntry.Order"/> then <see cref="NavigationEntry.Path"/> (ordinal) and caches the merged list.
/// A list built while link targets could not be looked up may lack links, so it is kept only for
/// <see cref="NavigationOptions.FailurePauseSeconds"/>.
/// </summary>
public sealed class NavigationService(
    IServiceScopeFactory scopeFactory,
    IMemoryCache memoryCache,
    INavigationTargetAvailability availability,
    IOptions<NavigationOptions> options) : INavigationService
{
    internal const string CacheKey = "VirtualEconomyIndex.Navigation.Entries";

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(NavigationArea area, CancellationToken cancellationToken)
    {
        var merged = await memoryCache.GetOrCreateAsync(
            CacheKey,
            async entry =>
            {
                var entries = await MergeAsync(cancellationToken).ConfigureAwait(false);
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(
                    availability.IsPausedAfterFailure ? options.Value.FailurePauseSeconds : options.Value.CacheSeconds);
                return entries;
            }).ConfigureAwait(false);

        return merged is null
            ? []
            : merged.Where(entry => entry.Area == area).ToList();
    }

    private async Task<IReadOnlyList<NavigationEntry>> MergeAsync(CancellationToken cancellationToken)
    {
        var entries = new List<NavigationEntry>();
        using var scope = scopeFactory.CreateScope();
        foreach (var provider in scope.ServiceProvider.GetServices<INavigationEntryProvider>())
        {
            entries.AddRange(await provider.GetEntriesAsync(cancellationToken).ConfigureAwait(false));
        }

        return entries
            .OrderBy(entry => entry.Order)
            .ThenBy(entry => entry.Path, StringComparer.Ordinal)
            .ToList();
    }
}
