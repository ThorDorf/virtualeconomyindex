using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.GameUpdateMonitorJob;

/// <summary>The reads and writes of <see cref="GameUpdateMonitorJob"/>.</summary>
public sealed class GameUpdateMonitorStore(VirtualEconomyIndexDbContext database, ISlugAllocator slugAllocator)
{
    private const string SlugEntityType = "GameUpdate";

    /// <summary>Not a valid slug, so it can never meet an allocated one; replaced in the same transaction.</summary>
    private const string PlaceholderSlug = "~";

    /// <summary>A value older than this before an update says nothing about the update.</summary>
    private const int MaximumDaysBeforeUpdate = 2;

    public Task<Dictionary<string, short>> ReadGamesAsync(IReadOnlyCollection<string> gameSlugs, CancellationToken cancellationToken) =>
        database.Set<Game>().AsNoTracking()
            .Where(game => gameSlugs.Contains(game.Slug))
            .ToDictionaryAsync(game => game.Slug, game => game.Identifier, StringComparer.Ordinal, cancellationToken);

    /// <summary>The source keys of the stored updates of one game and source.</summary>
    public async Task<HashSet<string>> ReadSourceKeysAsync(short gameIdentifier, GameUpdateSourceName sourceName, CancellationToken cancellationToken) =>
        await database.Set<GameUpdate>().AsNoTracking()
            .Where(update => update.GameIdentifier == gameIdentifier && update.SourceName == sourceName)
            .Select(update => update.SourceKey)
            .ToHashSetAsync(StringComparer.Ordinal, cancellationToken);

    public Task<bool> HasOpenEventModeAsync(CancellationToken cancellationToken) =>
        database.Set<GameUpdate>().AsNoTracking()
            .AnyAsync(update => update.EventModeStartedAtUtc != null && update.EventModeEndedAtUtc == null, cancellationToken);

    /// <summary>Ends every event mode that has lasted its duration; returns how many ended.</summary>
    public Task<int> EndEventModesAsync(DateTime nowUtc, int durationHours, CancellationToken cancellationToken)
    {
        var latestStartUtc = nowUtc.AddHours(-durationHours);
        return database.Set<GameUpdate>()
            .Where(update => update.EventModeStartedAtUtc != null && update.EventModeStartedAtUtc <= latestStartUtc && update.EventModeEndedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(update => update.EventModeEndedAtUtc, update => update.EventModeStartedAtUtc!.Value.AddHours(durationHours)),
                cancellationToken);
    }

    /// <summary>The last stored value of an index at or before a moment: the hourly one, else the daily one; null when there is no recent one.</summary>
    public async Task<decimal?> ReadIndexValueBeforeAsync(string indexSlug, DateTime momentUtc, CancellationToken cancellationToken)
    {
        var earliestUtc = momentUtc.AddDays(-MaximumDaysBeforeUpdate);
        // A daily value is the close of its day, so the day of the update itself is not yet "before".
        var today = momentUtc.Date;
        return await database.Set<IndexValue>().AsNoTracking()
            .Where(value => database.Set<MarketIndex>().Any(index => index.Identifier == value.IndexIdentifier && index.Slug == indexSlug)
                && value.PeriodStartUtc >= earliestUtc
                && ((value.Granularity == IndexValueGranularity.Hourly && value.PeriodStartUtc <= momentUtc)
                    || (value.Granularity == IndexValueGranularity.Daily && value.PeriodStartUtc < today)))
            .OrderBy(value => value.Granularity == IndexValueGranularity.Hourly ? 0 : 1)
            .ThenByDescending(value => value.PeriodStartUtc)
            .Select(value => (decimal?)value.Value)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>When the current value of an index was calculated; null when there is none or the index is not live.</summary>
    public Task<DateTime?> ReadIndexValueTimeAsync(string indexSlug, CancellationToken cancellationToken) =>
        database.Set<MarketIndex>().AsNoTracking()
            .Where(index => index.Slug == indexSlug && index.Status == IndexStatus.Live)
            .Select(index => index.CurrentValueAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Every live index of a game with constituents, a value in the last window and one from the window before it. The market value
    /// has no constituents: it jumps when a marketplace stops or starts answering, which is no move of prices. Values further apart, as after
    /// an outage, are not compared: that would report the change of days as a sharp move.
    /// </summary>
    public async Task<IReadOnlyList<IndexMove>> ReadIndexMovesAsync(DateTime nowUtc, int windowHours, CancellationToken cancellationToken)
    {
        var window = TimeSpan.FromHours(windowHours);
        var earliestUtc = nowUtc - (3 * window);
        var rows = await (from value in database.Set<IndexValue>().AsNoTracking()
                          join index in database.Set<MarketIndex>().AsNoTracking() on value.IndexIdentifier equals index.Identifier
                          where index.Status == IndexStatus.Live && index.GameIdentifier != null && index.Constituents.Any()
                              && value.Granularity == IndexValueGranularity.Hourly && value.PeriodStartUtc >= earliestUtc && value.PeriodStartUtc <= nowUtc
                          select new { index.Identifier, GameIdentifier = index.GameIdentifier!.Value, index.Slug, index.Name, value.PeriodStartUtc, value.Value })
            .ToListAsync(cancellationToken);

        var moves = new List<IndexMove>();
        foreach (var values in rows.GroupBy(row => row.Identifier).OrderBy(group => group.Key))
        {
            var newest = values.MaxBy(value => value.PeriodStartUtc)!;
            var before = values
                .Where(value => value.PeriodStartUtc <= newest.PeriodStartUtc - window && value.PeriodStartUtc >= newest.PeriodStartUtc - (2 * window))
                .MaxBy(value => value.PeriodStartUtc);
            if (before is { Value: > 0m } && newest.PeriodStartUtc >= nowUtc - window)
            {
                moves.Add(new IndexMove(newest.GameIdentifier, newest.Slug, newest.Name, before.Value, newest.Value));
            }
        }

        return moves;
    }

    /// <summary>Stores a new update with a slug made of <paramref name="slugSource"/> and, when given, its outbox message.</summary>
    public async Task InsertAsync(GameUpdate update, string slugSource, OwnerNotice? notice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(update);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        update.Slug = PlaceholderSlug;
        database.Set<GameUpdate>().Add(update);
        await database.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var slug = await slugAllocator.AllocateAsync(
            ScopeKeys.ForUpdates(update.GameIdentifier), slugSource, SlugEntityType, update.Identifier, cancellationToken).ConfigureAwait(false);
        update.Slug = slug.Value;
        if (notice is not null)
        {
            database.Set<NotificationOutboxMessage>().Add(new NotificationOutboxMessage
            {
                CreatedAtUtc = update.CreatedAtUtc,
                ChannelType = notice.ChannelType,
                RecipientAddress = notice.RecipientAddress,
                TemplateName = notice.TemplateName,
                PayloadJson = notice.PayloadJson,
                DeduplicationKey = string.Create(CultureInfo.InvariantCulture, $"game-update:{update.Identifier}"),
                Status = NotificationOutboxStatus.Pending,
                NextAttemptAtUtc = update.CreatedAtUtc,
            });
        }

        await database.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        database.ChangeTracker.Clear();
    }

    /// <summary>Gives the updates published since <paramref name="sinceUtc"/> the index value before them, also when the values were calculated afterwards from the price history.</summary>
    public async Task FillIndexValuesAsync(string indexSlug, DateTime sinceUtc, CancellationToken cancellationToken)
    {
        var updates = await database.Set<GameUpdate>().AsNoTracking()
            .Where(update => update.IndexValueBefore == null && update.PublishedAtUtc >= sinceUtc
                && database.Set<MarketIndex>().Any(index => index.Slug == indexSlug && index.GameIdentifier == update.GameIdentifier))
            .Select(update => new { update.Identifier, update.PublishedAtUtc })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var pending in updates)
        {
            if (await ReadIndexValueBeforeAsync(indexSlug, pending.PublishedAtUtc, cancellationToken).ConfigureAwait(false) is { } value)
            {
                await database.Set<GameUpdate>()
                    .Where(update => update.Identifier == pending.Identifier)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(update => update.IndexValueBefore, (decimal?)value), cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Stores the first price of every released item and container that has none yet and is now listed by enough marketplaces;
    /// returns how many got one. It never changes a stored first price.
    /// </summary>
    public async Task<int> StoreFirstPricesAsync(int minimumMarketplaces, CancellationToken cancellationToken)
    {
        var items = await database.Database.ExecuteSqlAsync(
            $"""
            UPDATE game_update_entities AS entity
            JOIN items AS item ON item.identifier = entity.entity_identifier
            JOIN reference_prices AS price ON price.variant_identifier = item.default_variant_identifier
            SET entity.first_observed_price = price.price, entity.first_observed_at_utc = price.calculated_at_utc
            WHERE entity.entity_type = 'Item' AND entity.first_observed_price IS NULL AND price.price > 0 AND price.marketplace_count >= {minimumMarketplaces}
            """,
            cancellationToken).ConfigureAwait(false);
        var containers = await database.Database.ExecuteSqlAsync(
            $"""
            UPDATE game_update_entities AS entity
            JOIN containers AS container ON container.identifier = entity.entity_identifier
            JOIN items AS item ON item.identifier = container.item_identifier
            JOIN reference_prices AS price ON price.variant_identifier = item.default_variant_identifier
            SET entity.first_observed_price = price.price, entity.first_observed_at_utc = price.calculated_at_utc
            WHERE entity.entity_type = 'Container' AND entity.first_observed_price IS NULL AND price.price > 0 AND price.marketplace_count >= {minimumMarketplaces}
            """,
            cancellationToken).ConfigureAwait(false);
        return items + containers;
    }

    /// <summary>True when the last <paramref name="count"/> finished runs of the job all failed.</summary>
    public async Task<bool> HaveLastRunsFailedAsync(string jobName, int count, CancellationToken cancellationToken)
    {
        var statuses = await database.Set<JobRun>().AsNoTracking()
            .Where(run => run.JobName == jobName && run.FinishedAtUtc != null)
            .OrderByDescending(run => run.StartedAtUtc)
            .Take(count)
            .Select(run => run.Status)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return statuses.Count == count && statuses.TrueForAll(status => status == JobRunStatus.Failed);
    }
}
