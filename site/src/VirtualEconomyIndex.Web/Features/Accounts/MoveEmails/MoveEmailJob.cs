using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;
using VirtualEconomyIndex.Worker.Jobs.MoversJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

/// <summary>
/// Writes one email to everybody who asked for it and has an item on the watchlist that moved a lot in 24 hours. A move counts only
/// when it passes the same checks as the lists of rises and falls, so that one odd offer sends no email. When more people have
/// news than emails are left for the day, those who waited longest come first.
/// </summary>
public sealed class MoveEmailJob(
    VirtualEconomyIndexDbContext database,
    IMoversStore moversStore,
    INotificationOutboxWriter outboxWriter,
    IPriceTextFormatter formatter,
    MoveEmailService service,
    IConfiguration configuration,
    IOptions<MoveEmailOptions> options,
    IOptions<MoversJobOptions> moversOptions,
    TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(MoveEmailJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        if (!MoveEmailOptions.IsOn(configuration))
        {
            return JobStepResult.Completed(0, 0, "Move emails: switched off");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        now = new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var room = options.Value.MaximumEmailsPerDay - await CountEmailsOfTodayAsync(now, cancellationToken);
        if (room <= 0)
        {
            return JobStepResult.Completed(0, 0, "Move emails: none left for today");
        }

        var moves = await ReadMovesAsync(now, cancellationToken);
        var confirmed = await ConfirmAsync(moves, now, cancellationToken);
        var lists = moves
            .Where(move => confirmed.ContainsKey(move.VariantIdentifier))
            .GroupBy(move => (move.ListIdentifier, move.UserIdentifier, move.LastEmailAtUtc))
            .OrderBy(list => list.Key.LastEmailAtUtc ?? DateTime.MinValue)
            .ThenBy(list => list.Key.ListIdentifier)
            .Take(room)
            .ToList();
        var variants = lists.SelectMany(list => list.Select(move => move.VariantIdentifier)).Distinct().ToList();
        var items = await AlertItemQuery.Build(database, variants).ToDictionaryAsync(item => item.VariantIdentifier, cancellationToken);
        var written = 0;
        foreach (var list in lists)
        {
            var moved = list
                .Where(move => items.GetValueOrDefault(move.VariantIdentifier) is { ReferencePrice: not null, ReferencePriceAtUtc: not null })
                .OrderByDescending(move => Math.Abs(confirmed[move.VariantIdentifier]))
                .Select(move => items[move.VariantIdentifier])
                .ToList();
            written += moved.Count > 0 && await WriteAsync(list.Key.ListIdentifier, list.Key.UserIdentifier, moved, confirmed, now, cancellationToken) ? 1 : 0;
        }

        return JobStepResult.Completed(written, 0, $"Move emails: {written} written, {confirmed.Count} of {moves.Select(move => move.VariantIdentifier).Distinct().Count()} moves confirmed");
    }

    /// <summary>Alert, weekly and move emails that were sent today or still wait.</summary>
    private Task<int> CountEmailsOfTodayAsync(DateTime now, CancellationToken cancellationToken)
    {
        var today = now.Date;
        return database.Set<NotificationOutboxMessage>().AsNoTracking().CountAsync(
            message => (message.TemplateName == NotificationTemplateNames.AlertTriggered
                    || message.TemplateName == NotificationTemplateNames.WeeklyEmail
                    || message.TemplateName == NotificationTemplateNames.ItemsMoved)
                && (message.Status == NotificationOutboxStatus.Pending
                    || message.Status == NotificationOutboxStatus.Sending
                    || (message.Status == NotificationOutboxStatus.Sent && message.SentAtUtc >= today)),
            cancellationToken);
    }

    /// <summary>Every item that moved enough, for each list whose owner may get an email now.</summary>
    private Task<List<ListMove>> ReadMovesAsync(DateTime now, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var lastEmailBefore = now.AddHours(-settings.HoursBetweenEmails);
        var oldestPrice = now.AddHours(-settings.MaximumPriceAgeHours);
        var (rise, fall) = (settings.MinimumChangePercent, -settings.MinimumChangePercent);
        return (
            from list in database.Set<Watchlist>().AsNoTracking()
            where list.MoveEmailsSinceUtc != null && (list.LastMoveEmailAtUtc == null || list.LastMoveEmailAtUtc <= lastEmailBefore)
            where database.Set<NotificationChannel>().Any(channel => channel.UserIdentifier == list.UserIdentifier
                && channel.ChannelType == NotificationChannelType.Email && channel.IsVerified && channel.IsEnabled)
            join entry in database.Set<WatchlistItem>().AsNoTracking() on list.Identifier equals entry.WatchlistIdentifier
            join price in database.Set<ReferencePrice>().AsNoTracking() on entry.VariantIdentifier equals price.VariantIdentifier
            where price.CalculatedAtUtc >= oldestPrice && (price.ChangePercent24Hours >= rise || price.ChangePercent24Hours <= fall)
            join variant in database.Set<ItemVariant>().AsNoTracking() on price.VariantIdentifier equals variant.Identifier
            join item in database.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
            join game in database.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
            where game.IsReleased
            select new ListMove(list.Identifier, list.UserIdentifier, list.LastMoveEmailAtUtc, variant.Identifier, game.Identifier, game.Slug))
            .ToListAsync(cancellationToken);
    }

    /// <summary>The change of each version whose move is real.</summary>
    private async Task<Dictionary<int, decimal>> ConfirmAsync(List<ListMove> moves, DateTime now, CancellationToken cancellationToken)
    {
        var confirmed = new Dictionary<int, decimal>();
        foreach (var game in moves.GroupBy(move => (move.GameIdentifier, move.GameSlug)))
        {
            var rules = RulesOf(game.Key.GameSlug);
            var candidates = await moversStore.ReadCheckedCandidatesAsync(game.Key.GameIdentifier, rules, now, game.Select(move => move.VariantIdentifier).ToHashSet(), cancellationToken);
            foreach (var candidate in candidates)
            {
                if (candidate.ChangeFor(MoversWindowKeys.Hours24) is { } change && Math.Abs(change) >= options.Value.MinimumChangePercent)
                {
                    confirmed[candidate.VariantIdentifier] = change;
                }
            }
        }

        return confirmed;
    }

    private MoversRules RulesOf(string gameSlug)
    {
        var movers = moversOptions.Value;
        var rules = movers.RulesOf(gameSlug);
        if (!movers.Games.ContainsKey(gameSlug))
        {
            return rules.For(gameSlug, new Dictionary<string, MoversGameOptions> { [gameSlug] = options.Value.OtherGames });
        }

        var settings = options.Value;
        rules = rules with { MinimumPrice = rules.MinimumPrice * settings.MinimumPricePercentOfMovers / 100m };
        return rules.ConfirmedByOffersAbovePercent is { } limit
            ? rules with { ConfirmedByOffersAbovePercent = Math.Max(limit, settings.ConfirmedByOffersAbovePercent), SteadyPrices = rules.SteadyPrices ?? settings.SteadyOffers }
            : rules;
    }

    private async Task<bool> WriteAsync(long listIdentifier, long userIdentifier, List<AlertItem> moved, Dictionary<int, decimal> changes, DateTime now, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Its owner may have switched the emails off since the list was read.
        var marked = await database.Set<Watchlist>()
            .Where(list => list.Identifier == listIdentifier && list.MoveEmailsSinceUtc != null)
            .ExecuteUpdateAsync(update => update.SetProperty(list => list.LastMoveEmailAtUtc, now), cancellationToken);
        var address = await database.Set<NotificationChannel>().AsNoTracking()
            .Where(channel => channel.UserIdentifier == userIdentifier && channel.ChannelType == NotificationChannelType.Email && channel.IsVerified && channel.IsEnabled)
            .OrderBy(channel => channel.Identifier)
            .Select(channel => channel.Address)
            .FirstOrDefaultAsync(cancellationToken);
        if (marked == 0 || address is null)
        {
            return false;
        }

        var shown = moved.Take(options.Value.ItemsPerEmail).ToList();
        outboxWriter.Add(new NotificationOutboxRequest(
            userIdentifier,
            NotificationChannelType.Email,
            address,
            NotificationTemplateNames.ItemsMoved,
            new ItemsMovedPayload(
                [.. shown.Select(item => new ItemsMovedItem(
                    item.DisplayName,
                    item.Path,
                    formatter.FormatPrice(item.ReferencePrice!.Value, item.CurrencyCode),
                    changes[item.VariantIdentifier] > 0m,
                    formatter.FormatChangePercent(Math.Abs(changes[item.VariantIdentifier])).TrimStart('+'),
                    ItemDrawing.RealPicture(item.ImageSourceUrl)))],
                moved.Count - shown.Count,
                shown.Min(item => item.ReferencePriceAtUtc!.Value),
                service.SmallestMoveText,
                IndexModel.PagePath,
                service.StopPathOf(listIdentifier)),
            string.Create(CultureInfo.InvariantCulture, $"items-moved:{listIdentifier}:{now:yyyyMMddHHmmss}")));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private sealed record ListMove(long ListIdentifier, long UserIdentifier, DateTime? LastEmailAtUtc, int VariantIdentifier, short GameIdentifier, string GameSlug);
}
