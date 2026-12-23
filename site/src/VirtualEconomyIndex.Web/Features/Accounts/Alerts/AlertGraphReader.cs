using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>Reads the daily closes behind the graphs of the alert pages, for all items at once.</summary>
public sealed class AlertGraphReader(IWatchedItemsQuery watchedItemsQuery, IOptions<AlertsOptions> options, TimeProvider timeProvider)
{
    /// <summary>The closes per version, oldest first. An item whose page is not served has none.</summary>
    public async Task<IReadOnlyDictionary<int, IReadOnlyList<decimal>>> ReadAsync(IEnumerable<AlertItem> items, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var requests = items.Select(item => item.Path).Distinct(StringComparer.Ordinal).Select(path => new WatchedItemRequest(path, today)).ToList();
        var watched = await watchedItemsQuery.GetAsync(requests, options.Value.GraphDays, cancellationToken);
        return watched
            .Where(item => item.VariantIdentifier is not null)
            .DistinctBy(item => item.VariantIdentifier)
            .ToDictionary(item => item.VariantIdentifier!.Value, IReadOnlyList<decimal> (item) => item.Closes.Select(close => close.Value).ToList());
    }

    /// <summary>The graph of one item, or null when there is too little history.</summary>
    public async Task<AlertGraph?> ReadAsync(AlertItem item, decimal? target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(item);
        var closes = await ReadAsync([item], cancellationToken);
        return AlertGraph.Build(closes.GetValueOrDefault(item.VariantIdentifier) ?? [], item.ReferencePrice, target);
    }
}
