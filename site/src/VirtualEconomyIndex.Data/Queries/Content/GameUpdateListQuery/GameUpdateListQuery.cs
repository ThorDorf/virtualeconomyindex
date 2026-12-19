using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>
/// Reads the update list of a game in at most 3 statements: the game, the newest published updates and the upcoming events,
/// each limited by <c>ix_game_updates_game_identifier_published_at_utc</c>. Event mode is active when its start is not after
/// now and its end is missing or after now.
/// </summary>
internal sealed class GameUpdateListQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider) : IGameUpdateListQuery
{
    private const int MinimumLimit = 1;
    private const int MaximumLimit = 50;

    public async Task<GameUpdateListReadModel?> GetAsync(string gameSlug, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, MinimumLimit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, MaximumLimit);

        return await cachedQuery.GetOrCreateAsync(
            $"GameUpdateList:{gameSlug}:{limit}",
            QueryCachePolicyNames.Editorial,
            [CacheTags.Content],
            token => ReadAsync(gameSlug, limit, token),
            cancellationToken);
    }

    private async Task<GameUpdateListReadModel?> ReadAsync(string gameSlug, int limit, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var game = await context.Set<Game>()
            .AsNoTracking()
            .Where(candidate => candidate.Slug == gameSlug)
            .Select(candidate => new GameUpdateListGameReadModel(candidate.Identifier, candidate.Slug, candidate.Name, candidate.ShortName))
            .FirstOrDefaultAsync(cancellationToken);

        if (game is null)
        {
            return null;
        }

        var publishedRows = await Updates(game.Identifier)
            .Where(update => update.Status == GameUpdateStatus.Published && update.PublishedAtUtc <= now)
            .OrderByDescending(update => update.PublishedAtUtc)
            .ThenByDescending(update => update.Identifier)
            .Take(limit)
            .Select(ToRow)
            .ToListAsync(cancellationToken);

        var upcomingRows = await Updates(game.Identifier)
            .Where(update => update.PublishedAtUtc > now && update.Status != GameUpdateStatus.Ignored)
            .OrderBy(update => update.PublishedAtUtc)
            .ThenBy(update => update.Identifier)
            .Take(limit)
            .Select(ToRow)
            .ToListAsync(cancellationToken);

        return new GameUpdateListReadModel(
            game,
            publishedRows.Select(row => ToEntry(row, now)).ToList(),
            upcomingRows.Select(row => ToEntry(row, now)).ToList());
    }

    private IQueryable<GameUpdate> Updates(short gameIdentifier) =>
        context.Set<GameUpdate>()
            .AsNoTracking()
            .Where(update => update.GameIdentifier == gameIdentifier);

    private static readonly Expression<Func<GameUpdate, GameUpdateListRow>> ToRow = update =>
        new GameUpdateListRow
        {
            Identifier = update.Identifier,
            UpdateType = update.UpdateType,
            Title = update.Title,
            Slug = update.Slug,
            PublishedAtUtc = update.PublishedAtUtc,
            EndsAtUtc = update.EndsAtUtc,
            EventModeStartedAtUtc = update.EventModeStartedAtUtc,
            EventModeEndedAtUtc = update.EventModeEndedAtUtc,
            UrlPath = update.ContentPage == null ? null : update.ContentPage.UrlPath,
        };

    private static GameUpdateListEntryReadModel ToEntry(GameUpdateListRow row, DateTime now) =>
        new(
            row.Identifier,
            row.UpdateType,
            row.Title,
            row.Slug,
            row.PublishedAtUtc,
            row.EndsAtUtc,
            row.UrlPath,
            IsEventModeActive(row, now));

    private static bool IsEventModeActive(GameUpdateListRow row, DateTime now) =>
        row.EventModeStartedAtUtc is { } started
        && started <= now
        && (row.EventModeEndedAtUtc is null || row.EventModeEndedAtUtc > now);
}
