using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>Reads the stories whose video is out, each with the price of its item.</summary>
public sealed class StoryReader(IWatchedItemsQuery itemsQuery, IOptionsSnapshot<StoryOptions> options, TimeProvider timeProvider)
{
    /// <summary>The newest first. A story whose item has no page or no price is left out.</summary>
    public async Task<IReadOnlyList<PricedStory>> ReadAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var published = options.Value.Items
            .Where(entry => entry.Value.PublishedAt <= now)
            .OrderByDescending(entry => entry.Value.PublishedAt)
            .ToList();
        var items = (await ReadItemsAsync(published.Select(entry => entry.Value.ItemPath), cancellationToken)).ToDictionary(item => item.Path, StringComparer.Ordinal);
        return
        [
            .. published
                .Where(entry => items.ContainsKey(entry.Value.ItemPath))
                .Select(entry => new PricedStory(entry.Key, entry.Value, items[entry.Value.ItemPath])),
        ];
    }

    /// <summary>The items of these addresses that have a price, in the order of the addresses.</summary>
    public async Task<IReadOnlyList<WatchedItemReadModel>> ReadItemsAsync(IEnumerable<string> paths, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var requests = paths.Distinct(StringComparer.Ordinal).Select(path => new WatchedItemRequest(path, today)).ToList();
        return requests.Count == 0
            ? []
            : [.. (await itemsQuery.GetAsync(requests, options.Value.HistoryDays, cancellationToken)).Where(item => item.Price is not null)];
    }
}
