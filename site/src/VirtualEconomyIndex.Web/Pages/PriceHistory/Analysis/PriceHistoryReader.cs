using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.PriceHistory.Collecting;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

/// <summary>Works out a <see cref="PriceHistorySnapshot"/> once per collected file and keeps it.</summary>
public sealed class PriceHistoryReader(IServiceScopeFactory scopes, CollectedPricesStore store, IOptions<PriceHistoryOptions> options)
{
    /// <summary>The weeks whose trades count as those of now.</summary>
    private const int TradeWeeks = 4;

    private readonly ConcurrentDictionary<string, (DateTime WrittenAtUtc, PriceHistorySnapshot? Snapshot)> snapshots = new(StringComparer.Ordinal);

    /// <summary>Null when the game has no such pages, is not released, or while no prices are collected.</summary>
    public async Task<PriceHistorySnapshot?> ReadAsync(string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        if (!options.Value.Games.TryGetValue(gameSlug, out var settings) || store.WrittenAtUtc(settings.ConnectorName) is not { } writtenAtUtc)
        {
            return null;
        }

        if (snapshots.TryGetValue(gameSlug, out var kept) && kept.WrittenAtUtc == writtenAtUtc)
        {
            return kept.Snapshot;
        }

        var snapshot = await BuildAsync(gameSlug, settings, writtenAtUtc, cancellationToken);
        snapshots[gameSlug] = (writtenAtUtc, snapshot);
        return snapshot;
    }

    private static PriceSeries SeriesOf(CollectedPrices collected, int firstWeek, int lastWeek)
    {
        var first = Math.Max(collected.FirstWeek, firstWeek);
        return new PriceSeries(first, [.. Enumerable.Range(first, lastWeek - first + 1).Select(week => (double)collected.Prices[Math.Min(week, collected.LastWeek) - collected.FirstWeek])]);
    }

    private async Task<PriceHistorySnapshot?> BuildAsync(string gameSlug, PriceHistoryGameOptions settings, DateTime writtenAtUtc, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var games = await scope.ServiceProvider.GetRequiredService<IGameListQuery>().GetAsync(cancellationToken);
        if (games.Games.FirstOrDefault(game => game.Slug == gameSlug) is not { } game)
        {
            return null;
        }

        var collected = await store.ReadAsync(settings.ConnectorName, cancellationToken);
        if (!collected.Items.TryGetValue(settings.BondName, out var bondPrices) || bondPrices.Prices.Count < settings.MinimumWeeks)
        {
            return null;
        }

        var names = settings.ItemNames.ToList();
        var rows = (await scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<Item>()
                .AsNoTracking()
                .Where(item => item.GameIdentifier == game.GameIdentifier && names.Contains(item.Name))
                .Select(item => new { item.Name, item.Slug, item.ImageSourceUrl })
                .ToListAsync(cancellationToken))
            .GroupBy(row => row.Name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        PriceHistoryItem? ItemOf(string name, string? groupSlug)
        {
            if (!rows.TryGetValue(name, out var row) || !collected.Items.TryGetValue(name, out var prices) || bondPrices.LastWeek - prices.FirstWeek + 1 < settings.MinimumWeeks || prices.Prices.Count == 0)
            {
                return null;
            }

            var series = SeriesOf(prices, bondPrices.FirstWeek, bondPrices.LastWeek);
            var trades = prices.DailyTrades.TakeLast(TradeWeeks + 1).Where(trade => trade > 0).ToList();
            return new PriceHistoryItem(name, row.Slug, row.ImageSourceUrl, groupSlug, series, trades.Count == 0 ? 0 : (long)trades.Average(), PriceHistoryCalculator.Swing(series, settings.SwingWeeks));
        }

        var items = settings.Groups.SelectMany(group => group.Items.Select(name => ItemOf(name, group.Slug))).OfType<PriceHistoryItem>().ToList();
        if (ItemOf(settings.BondName, null) is not { } bond || items.Count == 0)
        {
            return null;
        }

        var groups = items.GroupBy(item => item.GroupSlug!, StringComparer.Ordinal).ToDictionary(group => group.Key, group => PriceHistoryCalculator.Together([.. group.Select(item => item.Prices)]), StringComparer.Ordinal);
        groups[PriceHistoryPaths.AllItems] = PriceHistoryCalculator.Together([.. items.Select(item => item.Prices)]);
        return new PriceHistorySnapshot(game.GameIdentifier, game.Name, collected.LatestAtUtc > DateTime.MinValue ? collected.LatestAtUtc : writtenAtUtc, bond, items, groups);
    }
}
