using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>The week of the watchlist of one account.</summary>
public sealed class WeeklyWatchlistReader(ISavedWatchlistService watchlistService, IWatchedItemsQuery watchedItemsQuery, IOptions<NewsletterOptions> options, TimeProvider timeProvider)
{
    private const int DaysInWeek = 7;
    private const decimal SmallestShownChange = 0.1m;

    /// <summary>The largest moves on the list; empty when it is empty or nothing on it moved.</summary>
    public async Task<IReadOnlyList<WeeklyWatchedItem>> ReadAsync(long userIdentifier, CancellationToken cancellationToken)
    {
        var entries = await watchlistService.ListAsync(userIdentifier, cancellationToken);
        if (entries.Count == 0)
        {
            return [];
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var weekAgo = today.AddDays(-DaysInWeek);
        var items = await watchedItemsQuery.GetAsync(
            entries.Select(entry => new WatchedItemRequest(entry.Path, weekAgo)).ToList(),
            historyDays: 1,
            cancellationToken);
        return items
            .Where(item => item is { IsPriceCurrent: true, Price: not null, ChangePercentSinceAdded: not null } && Math.Abs(item.ChangePercentSinceAdded.Value) >= SmallestShownChange)
            .OrderByDescending(item => Math.Abs(item.ChangePercentSinceAdded!.Value))
            .Take(options.Value.WatchlistItems)
            .Select(item => new WeeklyWatchedItem(item.ItemName, item.VersionLabel, item.Path, ItemDrawing.RealPicture(item.ImageSourceUrl), item.GameSlug, item.CurrencyCode, item.Price!.Value, item.ChangePercentSinceAdded!.Value))
            .ToList();
    }
}
