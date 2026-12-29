using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>Reads the prices of the Roblox pages: first what each game sells, then each limited item, the one read longest ago first.</summary>
public sealed class RobloxPriceJob(RobloxClient client, RobloxPriceStore store, IOptions<RobloxOptions> options, TimeProvider timeProvider) : IBackgroundJob
{
    private const int PicturesPerRequest = 50;

    /// <summary>Time to write the file after the last answer.</summary>
    private static readonly TimeSpan Reserve = TimeSpan.FromSeconds(5);

    public string Name => nameof(RobloxPriceJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var due = store.Items.Where(item => item.ReadAtUtc < nowUtc.AddMinutes(-options.Value.RefreshMinutes)).OrderBy(item => item.ReadAtUtc).ToList();
        if (due.Count == 0)
        {
            return JobStepResult.Completed(0, 0, "Every price is new enough.");
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var remaining = context.DeadlineUtc - Reserve - nowUtc;
        deadline.CancelAfter(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
        var changed = new List<RobloxItem>();
        string? stoppedBy = null;
        var failed = 0;
        try
        {
            await ReadGamesAsync(due, changed, deadline.Token);
            await ReadLimitedItemsAsync(due, changed, deadline.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            stoppedBy = " The time was up.";
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            // Roblox asks for a pause or has changed an answer: the next run goes on with the oldest price.
            stoppedBy = " Stopped: " + exception.Message;
            failed = due.Count - changed.Count;
        }

        if (changed.Count > 0)
        {
            store.Save(changed);
        }

        return JobStepResult.Completed(changed.Count, failed, string.Create(CultureInfo.InvariantCulture, $"{changed.Count} of {due.Count} prices read.{stoppedBy}"));
    }

    private async Task ReadGamesAsync(List<RobloxItem> due, List<RobloxItem> changed, CancellationToken cancellationToken)
    {
        var games = due.Where(item => item.Kind == RobloxItemKinds.Game).ToList();
        if (games.Count > 0)
        {
            var pictures = await client.GetGamePicturesAsync(games.Select(game => game.Id), cancellationToken);
            changed.AddRange(games.Select(game => Renew(game, null, pictures)));
        }

        foreach (var sold in due.Where(item => item.Kind is not RobloxItemKinds.Game and not RobloxItemKinds.Limited).GroupBy(item => item.Kind))
        {
            if (!options.Value.Games.TryGetValue(sold.Key, out var universeIdentifier))
            {
                continue;
            }

            var prices = await client.GetGamePricesAsync(universeIdentifier, cancellationToken);
            if (prices.Count == 0)
            {
                throw new InvalidOperationException($"Roblox named nothing that {sold.Key} sells.");
            }

            var pictures = await ReadPicturesAsync([.. sold], cancellationToken);
            changed.AddRange(sold.Select(item => Renew(item, prices.TryGetValue(item.Id, out var price) ? price : null, pictures)));
        }
    }

    private async Task ReadLimitedItemsAsync(List<RobloxItem> due, List<RobloxItem> changed, CancellationToken cancellationToken)
    {
        var limited = due.Where(item => item.Kind == RobloxItemKinds.Limited).ToList();
        if (limited.Count == 0)
        {
            return;
        }

        var pictures = await ReadPicturesAsync(limited, cancellationToken);
        foreach (var item in limited)
        {
            changed.Add(Renew(item, await ReadOfferAsync(item, cancellationToken), pictures));
            await Task.Delay(options.Value.MillisecondsBetweenRequests, cancellationToken);
        }
    }

    /// <summary>An item Roblox no longer knows has no price; it must not hold up those after it.</summary>
    private async Task<long?> ReadOfferAsync(RobloxItem item, CancellationToken cancellationToken)
    {
        try
        {
            return await client.GetCheapestOfferAsync(item.Id, cancellationToken);
        }
        catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            return null;
        }
    }

    private async Task<Dictionary<long, string>> ReadPicturesAsync(List<RobloxItem> items, CancellationToken cancellationToken)
    {
        var pictures = new Dictionary<long, string>();
        foreach (var part in items.Select(item => item.Icon).Distinct().Chunk(PicturesPerRequest))
        {
            foreach (var (icon, address) in await client.GetPicturesAsync(part, cancellationToken))
            {
                pictures[icon] = address;
            }
        }

        return pictures;
    }

    private RobloxItem Renew(RobloxItem item, long? price, IReadOnlyDictionary<long, string> pictures) =>
        item.WithPrice(price, timeProvider.GetUtcNow().UtcDateTime, options.Value.MaximumMultipleOfLastSales) with { Picture = pictures.GetValueOrDefault(item.Icon, item.Picture!) };
}
