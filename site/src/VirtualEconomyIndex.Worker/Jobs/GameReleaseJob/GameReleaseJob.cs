using System.Globalization;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.GameReleaseJob;

/// <summary>
/// Shows a game (<c>games.is_released</c>) by itself as soon as enough of its items have a page with a fresh price and the prices of
/// some well-known items are plausible (task EXP-012), so that no second publish is needed. Until then the summary, which the
/// owner status page shows, says what is missing. It never hides a game again.
/// </summary>
public sealed class GameReleaseJob(
    MySqlDataSource dataSource,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptions<GameReleaseJobOptions> options,
    TimeProvider timeProvider) : IBackgroundJob
{
    private const string FreshPrices = """
        SELECT item.name, price.price
        FROM games AS game
        JOIN items AS item ON item.game_identifier = game.identifier
        JOIN reference_prices AS price ON price.variant_identifier = item.default_variant_identifier AND price.price > 0
        JOIN page_index_states AS page ON page.page_type = 'Item' AND page.entity_identifier = item.identifier AND page.state <> 'Hidden'
        WHERE game.identifier = @gameIdentifier
            AND EXISTS (SELECT 1 FROM marketplace_listing_summaries AS summary
                WHERE summary.variant_identifier = item.default_variant_identifier AND summary.last_seen_at_utc >= @freshSinceUtc)
        """;

    public string Name => nameof(GameReleaseJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var outcomes = new List<string>();
        var releasedCount = 0;
        foreach (var (gameSlug, conditions) in options.Value.Games.OrderBy(game => game.Key, StringComparer.Ordinal))
        {
            if (await ReadHiddenGameAsync(connection, gameSlug, cancellationToken).ConfigureAwait(false) is not { } gameIdentifier)
            {
                outcomes.Add($"{gameSlug}: shown.");
                continue;
            }

            var prices = await ReadFreshPricesAsync(connection, gameIdentifier, conditions, cancellationToken).ConfigureAwait(false);
            if (FindObstacle(prices, conditions) is { } obstacle)
            {
                outcomes.Add($"{gameSlug}: hidden, {obstacle}.");
                continue;
            }

            await ReleaseAsync(connection, gameIdentifier, cancellationToken).ConfigureAwait(false);
            releasedCount++;
            outcomes.Add(string.Create(CultureInfo.InvariantCulture, $"{gameSlug}: shown from now on, with {prices.Count} priced items."));
        }

        return JobStepResult.Completed(releasedCount, 0, string.Join(' ', outcomes));
    }

    /// <summary>Why the game cannot be shown yet, or null when it can.</summary>
    internal static string? FindObstacle(IReadOnlyCollection<(string Name, decimal Price)> prices, GameReleaseConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(prices);
        ArgumentNullException.ThrowIfNull(conditions);

        if (prices.Count < conditions.MinimumPricedItems)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{prices.Count} of {conditions.MinimumPricedItems} items have a page with a fresh price");
        }

        foreach (var (name, range) in conditions.PlausiblePrices.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            var found = prices.Where(price => price.Name == name).Select(price => price.Price).ToList();
            if (found.Count == 0)
            {
                return $"{name} has no fresh price";
            }

            if (found.Any(price => price < range.Minimum || price > range.Maximum))
            {
                return string.Create(CultureInfo.InvariantCulture, $"the price of {name} is {found[0]:0.##}, expected {range.Minimum:0.##} to {range.Maximum:0.##}");
            }
        }

        return null;
    }

    private static async Task<short?> ReadHiddenGameAsync(MySqlConnection connection, string gameSlug, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT identifier, is_released FROM games WHERE slug = @gameSlug";
        command.Parameters.AddWithValue("@gameSlug", gameSlug);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException($"GameRelease:Games names the game {gameSlug}, which does not exist.");
        }

        return reader.GetBoolean(1) ? null : reader.GetInt16(0);
    }

    private async Task<List<(string Name, decimal Price)>> ReadFreshPricesAsync(
        MySqlConnection connection,
        short gameIdentifier,
        GameReleaseConditions conditions,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = FreshPrices;
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
        command.Parameters.AddWithValue("@freshSinceUtc", timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-conditions.MaximumPriceAgeMinutes));
        var prices = new List<(string Name, decimal Price)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            prices.Add((reader.GetString(0), reader.GetDecimal(1)));
        }

        return prices;
    }

    private async Task ReleaseAsync(MySqlConnection connection, short gameIdentifier, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE games SET is_released = 1 WHERE identifier = @gameIdentifier";
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await cacheInvalidationEventWriter.WriteAsync(
            [CacheTags.Home, CacheTags.Game(gameIdentifier), CacheTags.Catalogue(gameIdentifier), CacheTags.Sitemap],
            purgesEdge: true,
            cancellationToken).ConfigureAwait(false);
    }
}
