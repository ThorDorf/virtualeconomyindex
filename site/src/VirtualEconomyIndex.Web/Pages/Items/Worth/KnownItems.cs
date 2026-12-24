using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Items.Worth;

/// <summary>A well known item of a game with its price, as something to compare with.</summary>
public sealed record KnownItem(string GameSlug, string GameName, string Name, string Path, string? ImageKey, decimal Price);

/// <summary>
/// The well known items of every game, kept in memory. They are read in the background, so no visitor waits for them: until they are
/// there the page leaves the comparison out, and old ones are shown while new ones are read.
/// </summary>
public sealed partial class KnownItems(IServiceScopeFactory scopes, TimeProvider timeProvider, IOptions<ItemWorthOptions> options, ILogger<KnownItems> logger)
{
    /// <summary>The key of the games priced in dollars, which are compared with each other.</summary>
    private const string Dollars = "";

    private readonly ConcurrentDictionary<string, Shelf> shelves = new(StringComparer.Ordinal);

    /// <summary>The items to compare with, best known first: of every game with prices in dollars, or of the game itself when it has a currency of its own.</summary>
    public IReadOnlyList<KnownItem> For(string gameSlug, bool isInDollars)
    {
        var key = isInDollars ? Dollars : gameSlug;
        var shelf = shelves.GetOrAdd(key, _ => new Shelf());
        var now = timeProvider.GetUtcNow();
        if (now >= shelf.RefreshAt && Interlocked.CompareExchange(ref shelf.Refreshing, 1, 0) == 0)
        {
            _ = Task.Run(() => RefreshAsync(key, shelf));
        }

        return shelf.Items;
    }

    private async Task RefreshAsync(string key, Shelf shelf)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var games = (await scope.ServiceProvider.GetRequiredService<IGameListQuery>().GetAsync(CancellationToken.None)).Games
                .Where(game => key == Dollars ? game.NativeCurrencyCode is null : game.Slug == key);
            var marketMap = scope.ServiceProvider.GetRequiredService<IMarketMapQuery>();
            var found = new List<KnownItem>();
            foreach (var game in games)
            {
                found.AddRange((await marketMap.GetAsync(game.Slug, key == Dollars ? options.Value.CandidateCount : options.Value.OwnCurrencyCandidateCount, CancellationToken.None))
                    .Where(item => (key != Dollars || item.Price.Amount >= options.Value.MinimumPrice) && KnownItemName.Of(item.Name).Length <= options.Value.NameMaximumLength)
                    .Select(item => new KnownItem(game.Slug, game.Name, KnownItemName.Of(item.Name), item.PagePath, item.ImageSourceUrl, item.Price.Amount)));
            }

            shelf.Items = found;
        }
#pragma warning disable CA1031 // A comparison is an extra: without it the page is whole, and the next refresh tries again.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            LogRefreshFailed(logger, exception, key);
        }
        finally
        {
            shelf.RefreshAt = timeProvider.GetUtcNow().AddMinutes(options.Value.RefreshMinutes);
            Volatile.Write(ref shelf.Refreshing, 0);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The well known items of \"{Key}\" could not be read; the item pages go on without the new ones.")]
    private static partial void LogRefreshFailed(ILogger logger, Exception exception, string key);

    private sealed class Shelf
    {
        public volatile IReadOnlyList<KnownItem> Items = [];
        public DateTimeOffset RefreshAt = DateTimeOffset.MinValue;
        public int Refreshing;
    }
}

public static class KnownItemName
{
    /// <summary>"Latias &amp; Latios GX (Alternate Full Art) 170/181" is known as "Latias &amp; Latios GX", and "AWP | Dragon Lore" as "AWP Dragon Lore".</summary>
    public static string Of(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return (name.IndexOf(" (", StringComparison.Ordinal) is > 0 and var end ? name[..end] : name).TrimStart('★', ' ').Replace(" | ", " ", StringComparison.Ordinal);
    }
}
