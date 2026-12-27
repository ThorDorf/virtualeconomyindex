using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;

/// <summary>
/// Claims rows of <c>notification_outbox</c> with <c>FOR UPDATE SKIP LOCKED</c>, so two callers never send one row twice, renders
/// and sends them, and stores the outcome. While a row is being sent its <c>next_attempt_at_utc</c> holds the time of the claim.
/// Sign-in links go first. The weekly email goes last. The payload of a finished message with a secret link is erased.
/// </summary>
internal sealed partial class NotificationDispatcher(
    VirtualEconomyIndexDbContext context,
    MySqlDataSource dataSource,
    NotificationTemplateRegistry templates,
    IEnumerable<INotificationSender> senders,
    IOptions<NotificationsOptions> notificationsOptions,
    IOptions<NotificationDispatchJobOptions> dispatchOptions,
    TimeProvider timeProvider,
    ILogger<NotificationDispatcher> logger) : INotificationDispatcher
{
    private const string EmptyPayload = "{}";
    private const int MaximumErrorLength = 500;

    /// <summary>No new message is started this close to the deadline.</summary>
    private static readonly TimeSpan DeadlineMargin = TimeSpan.FromSeconds(12);

    private const string RecoverStatement = """
        UPDATE notification_outbox SET status = 'Pending' WHERE status = 'Sending' AND next_attempt_at_utc < @stuckBefore
        """;

    private const string SelectDueStatement = """
        SELECT identifier FROM notification_outbox
        WHERE status = 'Pending' AND next_attempt_at_utc <= @now
        ORDER BY (template_name IN ('MagicLink', 'NewsletterConfirmation')) DESC, (template_name = 'WeeklyEmail'), identifier
        LIMIT @batchSize
        FOR UPDATE SKIP LOCKED
        """;

    /// <summary>A new message is due whatever its time says: the column rounds to whole seconds, so it can lie half a second ahead.</summary>
    private const string SelectOneStatement = """
        SELECT identifier FROM notification_outbox
        WHERE deduplication_key = @deduplicationKey AND status = 'Pending' AND attempt_count = 0
        FOR UPDATE SKIP LOCKED
        """;

    private const string ClaimStatement = """
        UPDATE notification_outbox SET status = 'Sending', next_attempt_at_utc = @now WHERE identifier = @identifier
        """;

    private DateTime Now
    {
        get
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            return new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        }
    }

    public async Task<NotificationDispatchSummary> DispatchDueAsync(DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        var settings = dispatchOptions.Value;
        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
        await using (var recover = new MySqlCommand(RecoverStatement, connection))
        {
            recover.Parameters.AddWithValue("@stuckBefore", Now.AddMinutes(-settings.StuckSendingMinutes));
            await recover.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        var total = NotificationDispatchSummary.Empty;
        while (Now < deadlineUtc - DeadlineMargin)
        {
            var identifiers = await ClaimAsync(SelectDueStatement, command => command.Parameters.AddWithValue("@batchSize", settings.BatchSize), cancellationToken).ConfigureAwait(false);
            if (identifiers.Count == 0)
            {
                break;
            }

            total = total.Add(await SendClaimedAsync(identifiers, deadlineUtc, cancellationToken).ConfigureAwait(false));
        }

        return total;
    }

    public async Task<NotificationDispatchSummary> DispatchOneAsync(string deduplicationKey, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deduplicationKey);
        var identifiers = await ClaimAsync(SelectOneStatement, command => command.Parameters.AddWithValue("@deduplicationKey", deduplicationKey), cancellationToken).ConfigureAwait(false);
        return await SendClaimedAsync(identifiers, DateTime.MaxValue, cancellationToken).ConfigureAwait(false);
    }

    private async Task<List<long>> ClaimAsync(string selectStatement, Action<MySqlCommand> addParameters, CancellationToken cancellationToken)
    {
        var now = Now;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var identifiers = new List<long>();
#pragma warning disable CA2100 // One of the two constant statements above.
        await using (var select = new MySqlCommand(selectStatement, connection, transaction))
#pragma warning restore CA2100
        {
            select.Parameters.AddWithValue("@now", now);
            addParameters(select);
            await using var reader = await select.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                identifiers.Add(reader.GetInt64(0));
            }
        }

        foreach (var identifier in identifiers)
        {
            await using var claim = new MySqlCommand(ClaimStatement, connection, transaction);
            claim.Parameters.AddWithValue("@now", now);
            claim.Parameters.AddWithValue("@identifier", identifier);
            await claim.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return identifiers;
    }

    private async Task<NotificationDispatchSummary> SendClaimedAsync(List<long> identifiers, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        if (identifiers.Count == 0)
        {
            return NotificationDispatchSummary.Empty;
        }

        var rows = await context.Set<NotificationOutboxMessage>().AsNoTracking()
            .Where(row => identifiers.Contains(row.Identifier))
            .ToDictionaryAsync(row => row.Identifier, cancellationToken)
            .ConfigureAwait(false);
        var (sent, failed, held) = (0, 0, 0);
        foreach (var identifier in identifiers)
        {
            // A row can be gone when its account was deleted in between.
            if (!rows.TryGetValue(identifier, out var row))
            {
                continue;
            }

            if (deadlineUtc != DateTime.MaxValue && Now >= deadlineUtc - DeadlineMargin)
            {
                await HoldAsync(row, Now, cancellationToken).ConfigureAwait(false);
                held++;
                continue;
            }

            switch (await SendAsync(row, cancellationToken).ConfigureAwait(false))
            {
                case NotificationOutboxStatus.Sent:
                    sent++;
                    break;
                case NotificationOutboxStatus.Pending:
                    held++;
                    break;
                default:
                    failed++;
                    break;
            }
        }

        LogDispatched(logger, identifiers.Count, sent, failed, held);
        return new NotificationDispatchSummary(identifiers.Count, sent, failed, held);
    }

    /// <summary>Sends one row, stores the outcome and returns the new status.</summary>
    private async Task<NotificationOutboxStatus> SendAsync(NotificationOutboxMessage row, CancellationToken cancellationToken)
    {
        var settings = dispatchOptions.Value;
        if (!notificationsOptions.Value.IsEnabled(row.ChannelType) || senders.FirstOrDefault(candidate => candidate.ChannelType == row.ChannelType) is not { } sender)
        {
            return await HoldAsync(row, Now.AddSeconds(settings.ProviderPauseSeconds), cancellationToken).ConfigureAwait(false);
        }

        if (row.TemplateName is NotificationTemplateNames.AlertTriggered or NotificationTemplateNames.ItemsMoved or NotificationTemplateNames.WeeklyEmail && await IsDailyLimitReachedAsync(row, cancellationToken).ConfigureAwait(false))
        {
            return await HoldAsync(row, Now.Date.AddDays(1), cancellationToken).ConfigureAwait(false);
        }

        NotificationMessage message;
        try
        {
            using var payload = JsonDocument.Parse(row.PayloadJson);
            if (row.TemplateName == NotificationTemplateNames.MagicLink && NotificationPayload.Read<MagicLinkPayload>(payload.RootElement).ExpiresAtUtc <= Now)
            {
                return await FinishAsync(row, NotificationOutboxStatus.Cancelled, row.AttemptCount, "The link expired before it could be sent", cancellationToken).ConfigureAwait(false);
            }

            var template = templates.Find(row.TemplateName, row.ChannelType)
                ?? throw new JsonException("No template has this name");
            message = template.Render(row.RecipientAddress, payload.RootElement) with { DeduplicationKey = row.DeduplicationKey };
        }
        catch (JsonException exception)
        {
            LogNotRendered(logger, row.Identifier, row.TemplateName);
            return await FinishAsync(row, NotificationOutboxStatus.Failed, row.AttemptCount, "Not rendered: " + exception.GetType().Name, cancellationToken).ConfigureAwait(false);
        }

        var result = await sender.SendAsync(message, cancellationToken).ConfigureAwait(false);
        var attempts = checked((byte)(row.AttemptCount + 1));
        switch (result.Status)
        {
            case NotificationSendStatus.Sent:
                await RecordDeliveryAsync(row, isDelivered: true, cancellationToken).ConfigureAwait(false);
                return await FinishAsync(row, NotificationOutboxStatus.Sent, attempts, null, cancellationToken).ConfigureAwait(false);
            case NotificationSendStatus.ProviderUnavailable:
                LogProviderUnavailable(logger, result.Error);
                var pause = row.TemplateName is NotificationTemplateNames.MagicLink or NotificationTemplateNames.NewsletterConfirmation ? settings.SignInLinkPauseSeconds : settings.ProviderPauseSeconds;
                return await HoldAsync(row, Now.AddSeconds(pause), cancellationToken, result.Error).ConfigureAwait(false);
            case NotificationSendStatus.TransientFailure when attempts < settings.MaximumAttempts:
                var wait = settings.BackoffSeconds[Math.Min(attempts, settings.BackoffSeconds.Count) - 1];
                await context.Set<NotificationOutboxMessage>().Where(stored => stored.Identifier == row.Identifier)
                    .ExecuteUpdateAsync(
                        update => update
                            .SetProperty(stored => stored.Status, NotificationOutboxStatus.Pending)
                            .SetProperty(stored => stored.AttemptCount, attempts)
                            .SetProperty(stored => stored.NextAttemptAtUtc, Now.AddSeconds(wait))
                            .SetProperty(stored => stored.LastError, Shorten(result.Error)),
                        cancellationToken)
                    .ConfigureAwait(false);
                return NotificationOutboxStatus.Pending;
            default:
                LogFailed(logger, row.Identifier, row.TemplateName, result.Error);
                await RecordDeliveryAsync(row, isDelivered: false, cancellationToken).ConfigureAwait(false);
                return await FinishAsync(row, NotificationOutboxStatus.Failed, attempts, result.Error, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<bool> IsDailyLimitReachedAsync(NotificationOutboxMessage row, CancellationToken cancellationToken)
    {
        var settings = dispatchOptions.Value;
        var today = Now.Date;
        var sentToday = context.Set<NotificationOutboxMessage>().AsNoTracking()
            .Where(sent => sent.Status == NotificationOutboxStatus.Sent
                && sent.SentAtUtc >= today
                && (sent.TemplateName == NotificationTemplateNames.AlertTriggered || sent.TemplateName == NotificationTemplateNames.ItemsMoved || sent.TemplateName == NotificationTemplateNames.WeeklyEmail));
        var sentCount = await sentToday.CountAsync(cancellationToken).ConfigureAwait(false);
        if (row.TemplateName == NotificationTemplateNames.WeeklyEmail)
        {
            return sentCount >= settings.MaximumWeeklyEmailsPerDay;
        }

        return sentCount >= settings.MaximumAlertsPerDay
            || await sentToday.CountAsync(sent => sent.TemplateName == NotificationTemplateNames.AlertTriggered && sent.UserIdentifier == row.UserIdentifier, cancellationToken).ConfigureAwait(false) >= settings.MaximumAlertsPerUserPerDay;
    }

    private async Task RecordDeliveryAsync(NotificationOutboxMessage row, bool isDelivered, CancellationToken cancellationToken)
    {
        if (row.UserIdentifier is not { } userIdentifier)
        {
            return;
        }

        var channel = await context.Set<NotificationChannel>()
            .FirstOrDefaultAsync(candidate => candidate.UserIdentifier == userIdentifier && candidate.ChannelType == row.ChannelType && candidate.Address == row.RecipientAddress, cancellationToken)
            .ConfigureAwait(false);
        if (channel is null || (isDelivered && channel.ConsecutiveFailureCount == 0))
        {
            return;
        }

        channel.ConsecutiveFailureCount = isDelivered ? (byte)0 : (byte)Math.Min(byte.MaxValue, channel.ConsecutiveFailureCount + 1);
        if (channel.IsEnabled && channel.ConsecutiveFailureCount >= dispatchOptions.Value.ChannelFailureLimit)
        {
            channel.IsEnabled = false;
            channel.DisabledReason = NotificationChannelDisabledReason.DeliveryFailures;
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        context.ChangeTracker.Clear();
    }

    private async Task<NotificationOutboxStatus> HoldAsync(NotificationOutboxMessage row, DateTime untilUtc, CancellationToken cancellationToken, string? error = null)
    {
        await context.Set<NotificationOutboxMessage>().Where(stored => stored.Identifier == row.Identifier)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(stored => stored.Status, NotificationOutboxStatus.Pending)
                    .SetProperty(stored => stored.NextAttemptAtUtc, untilUtc)
                    .SetProperty(stored => stored.LastError, Shorten(error)),
                cancellationToken)
            .ConfigureAwait(false);
        return NotificationOutboxStatus.Pending;
    }

    private async Task<NotificationOutboxStatus> FinishAsync(NotificationOutboxMessage row, NotificationOutboxStatus status, byte attempts, string? error, CancellationToken cancellationToken)
    {
        DateTime? sentAtUtc = status == NotificationOutboxStatus.Sent ? Now : null;
        var payload = NotificationTemplateNames.HoldsSecretLink(row.TemplateName) ? EmptyPayload : row.PayloadJson;
        await context.Set<NotificationOutboxMessage>().Where(stored => stored.Identifier == row.Identifier)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(stored => stored.Status, status)
                    .SetProperty(stored => stored.AttemptCount, attempts)
                    .SetProperty(stored => stored.SentAtUtc, sentAtUtc)
                    .SetProperty(stored => stored.PayloadJson, payload)
                    .SetProperty(stored => stored.LastError, Shorten(error)),
                cancellationToken)
            .ConfigureAwait(false);
        return status;
    }

    private static string? Shorten(string? error) => error is { Length: > MaximumErrorLength } ? error[..MaximumErrorLength] : error;

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Notifications: {ClaimedCount} claimed, {SentCount} sent, {FailedCount} failed, {HeldCount} held.")]
    private static partial void LogDispatched(ILogger logger, int claimedCount, int sentCount, int failedCount, int heldCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Error, Message = "Notification {Identifier} with template {TemplateName} could not be rendered.")]
    private static partial void LogNotRendered(ILogger logger, long identifier, string templateName);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "The email provider refuses our account, so messages wait: {Error}")]
    private static partial void LogProviderUnavailable(ILogger logger, string? error);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "Notification {Identifier} with template {TemplateName} was given up: {Error}")]
    private static partial void LogFailed(ILogger logger, long identifier, string templateName, string? error);
}
