using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.PlayerExchange;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Web.Pages.Items.PlayerExchange;

namespace VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

/// <summary>
/// Keeps the prices of the last 24 finished hours in memory, all items in one request an hour. They are fetched in the background when
/// somebody looks and a newer hour must exist; an hour that is here is never asked for again.
/// </summary>
public sealed partial class LastingFlipsFeed(
    IRuneScapeWikiItemClient itemClient,
    IServiceScopeFactory scopeFactory,
    IOptions<LastingFlipsOptions> options,
    IOptions<PlayerExchangeOptions> exchangeOptions,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    TimeProvider timeProvider,
    ILogger<LastingFlipsFeed> logger)
{
    private const int HoursShown = 24;
    private readonly ConcurrentDictionary<string, Day> days = new(StringComparer.Ordinal);

    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>The flips of the last 24 hours, or null for a game without hours and when the source gave none lately.</summary>
    public async Task<LastingFlipsSnapshot?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (Start(gameSlug) is not { } day)
        {
            return null;
        }

        var refresh = day.Running;

        if (day.Current is null)
        {
            await Task.WhenAny(refresh, Task.Delay(TimeSpan.FromSeconds(settings.FirstVisitWaitSeconds), cancellationToken));
        }

        return day.Current is { } snapshot && NowUtc - snapshot.EndUtc <= TimeSpan.FromHours(settings.MaximumAgeHours) ? snapshot : null;
    }

    /// <summary>Whether prices are here already, for a page that must not wait. Without them they are asked for, so that a later look finds them.</summary>
    public bool IsReady(string gameSlug) => Start(gameSlug)?.Current is not null;

    /// <summary>Fetches the hours that are missing in the background; null for a game without hours.</summary>
    private Day? Start(string gameSlug)
    {
        if (!options.Value.Games.TryGetValue(gameSlug, out var game) || !connectorOptions.Get(game.ConnectorName).Enabled)
        {
            return null;
        }

        var day = days.GetOrAdd(gameSlug, _ => new Day());
        lock (day.Gate)
        {
            if (day.Running.IsCompleted && NowUtc >= day.NextFetchUtc)
            {
                day.Running = Task.Run(() => RefreshAsync(gameSlug, game, day), CancellationToken.None);
            }
        }

        return day;
    }

    private async Task RefreshAsync(string gameSlug, LastingFlipsGame game, Day day)
    {
        var settings = options.Value;
        var now = NowUtc.AddSeconds(-settings.PublishDelaySeconds);
        var endUtc = now.Date.AddHours(now.Hour);
        try
        {
            foreach (var old in day.Hours.Keys.Where(start => start < endUtc.AddHours(-HoursShown)).ToList())
            {
                day.Hours.Remove(old);
            }

            for (var start = endUtc.AddHours(-HoursShown); start < endUtc; start = start.AddHours(1))
            {
                if (day.Hours.ContainsKey(start))
                {
                    continue;
                }

                var prices = await itemClient.GetHourPricesAsync(game.ConnectorName, start, CancellationToken.None);

                // The newest hour comes a little later. An older one without prices was an outage: nothing is known about it.
                if (prices.Count == 0 && start == endUtc.AddHours(-1))
                {
                    day.NextFetchUtc = NowUtc.AddSeconds(settings.RetrySeconds);
                    return;
                }

                day.Hours[start] = prices;
            }

            day.Current = await BuildAsync(gameSlug, game, day.Hours, endUtc);
            day.NextFetchUtc = endUtc.AddHours(1).AddSeconds(settings.PublishDelaySeconds);
        }
#pragma warning disable CA1031 // Nobody waits for this task; the pages go on without the newest hour and the next look tries again.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            LogRefreshFailed(exception);
            day.NextFetchUtc = NowUtc.AddSeconds(settings.RetrySeconds);
        }
    }

    private async Task<LastingFlipsSnapshot> BuildAsync(string gameSlug, LastingFlipsGame game, Dictionary<DateTime, IReadOnlyDictionary<int, RuneScapeWikiHourPrices>> hours, DateTime endUtc)
    {
        var settings = options.Value;
        var exchange = exchangeOptions.Value;
        var day = Enumerable.Range(0, HoursShown).Select(hour => hours[endUtc.AddHours(hour - HoursShown)]).ToList();
        var candidates = day.SelectMany(hour => hour)
            .Where(entry => entry.Value is { BuyPrice: not null, SellPrice: not null })
            .GroupBy(entry => entry.Key)
            .Where(entries => entries.Count() >= settings.MinimumPricedHours)
            .ToDictionary(entries => entries.Key.ToString(CultureInfo.InvariantCulture), entries => entries.Key);
        await using var scope = scopeFactory.CreateAsyncScope();
        var items = await scope.ServiceProvider.GetRequiredService<IMarketplaceItemsQuery>()
            .GetAsync(gameSlug, game.MarketplaceSlug, candidates.Keys, CancellationToken.None);

        var records = new Dictionary<string, FlipRecord>(StringComparer.Ordinal);
        var listed = new List<LastingFlip>();
        foreach (var (externalIdentifier, item) in items)
        {
            if (game.LeftOutItems.Contains(item.Slug))
            {
                continue;
            }

            var prices = day.Select(hour => hour.GetValueOrDefault(candidates[externalIdentifier])).ToList();
            var record = FlipRecord.Of(prices.Select(hour => (hour.SellPrice, hour.BuyPrice)), exchange.Games[gameSlug].TaxOf(item.Slug));
            var highest = prices.Max(hour => hour.BuyPrice);
            if (record.TypicalProfit is not { } profit || Math.Abs(profit) > highest * exchange.MaximumFlipSharePercent / 100m)
            {
                continue;
            }

            records[item.PagePath] = record;
            if (profit > 0m
                && profit >= settings.MinimumProfit
                && record.ProfitableHours >= settings.MinimumProfitableHours
                && GameAttributeSerializer.Deserialize<PlayerExchangeItemAttributes>(item.AttributesJson)?.BuyLimit is > 0 and var limit
                && Math.Min(prices.Sum(hour => hour.BoughtCount), prices.Sum(hour => hour.SoldCount)) >= limit * settings.MinimumDailyBuyLimits)
            {
                listed.Add(new LastingFlip(item.Name, item.PagePath, record, profit, limit) { ImageKey = item.ImageSourceUrl });
            }
        }

        return new LastingFlipsSnapshot(endUtc, records, [.. listed.OrderByDescending(flip => flip.ProfitPerBuyLimit).ThenBy(flip => flip.Name, StringComparer.Ordinal).Take(settings.ListedCount)]);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The prices of the last 24 hours could not be completed; the flips are those of before or left out.")]
    private partial void LogRefreshFailed(Exception exception);

    /// <summary>What is known about one game. Only its running task touches the hours.</summary>
    private sealed class Day
    {
        public Lock Gate { get; } = new();

        public Dictionary<DateTime, IReadOnlyDictionary<int, RuneScapeWikiHourPrices>> Hours { get; } = [];

        public Task Running { get; set; } = Task.CompletedTask;

        public DateTime NextFetchUtc { get; set; }

        public volatile LastingFlipsSnapshot? Current;
    }
}
