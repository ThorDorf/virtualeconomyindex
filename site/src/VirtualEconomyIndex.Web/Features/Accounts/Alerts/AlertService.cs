using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

internal sealed class AlertService(
    VirtualEconomyIndexDbContext context,
    IOptions<AlertsOptions> alertsOptions,
    IOptions<FreePlanOptions> planOptions,
    TimeProvider timeProvider) : IAlertService
{
    public Task<AlertItem?> FindItemAsync(string? itemPath, CancellationToken cancellationToken) =>
        AlertItemPath.FindAsync(context, itemPath, cancellationToken);

    public async Task<AlertSaveStatus> CheckAsync(AlertDraft draft, CancellationToken cancellationToken) =>
        Check(draft, await FindItemAsync(draft.ItemPath, cancellationToken));

    public async Task<AlertSaveStatus> CreateAsync(long userIdentifier, AlertDraft draft, CancellationToken cancellationToken)
    {
        var item = await FindItemAsync(draft.ItemPath, cancellationToken);
        if (Check(draft, item) is not AlertSaveStatus.Saved and var refusal)
        {
            return refusal;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // The row lock on the user makes two simultaneous requests of one user count one after the other.
        var isUserKnown = await context.Set<ApplicationUser>()
            .Where(user => user.Id == userIdentifier)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.PreferredCurrencyCode, user => user.PreferredCurrencyCode), cancellationToken) > 0
            || await context.Set<ApplicationUser>().AnyAsync(user => user.Id == userIdentifier, cancellationToken);
        if (!isUserKnown)
        {
            return AlertSaveStatus.AccountNotFound;
        }

        var alert = new Alert { CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime, UserIdentifier = userIdentifier, VariantIdentifier = item!.VariantIdentifier };
        Apply(alert, draft, item);

        var isDuplicate = await context.Set<Alert>().AnyAsync(
            stored => stored.UserIdentifier == userIdentifier
                && stored.VariantIdentifier == alert.VariantIdentifier
                && stored.ConditionType == alert.ConditionType
                && stored.ThresholdValue == alert.ThresholdValue
                && stored.PriceBasis == alert.PriceBasis
                && stored.WindowKey == alert.WindowKey
                && stored.IsRepeating == alert.IsRepeating
                && stored.IsEnabled
                && (stored.State == AlertState.Active || stored.State == AlertState.CoolingDown),
            cancellationToken);
        if (isDuplicate)
        {
            return AlertSaveStatus.Saved;
        }

        if (await context.Set<Alert>().CountAsync(stored => stored.UserIdentifier == userIdentifier, cancellationToken) >= planOptions.Value.MaximumAlerts)
        {
            return AlertSaveStatus.LimitReached;
        }

        var channels = await context.Set<NotificationChannel>()
            .Where(channel => channel.UserIdentifier == userIdentifier && channel.ChannelType == NotificationChannelType.Email && channel.IsVerified)
            .Select(channel => channel.Identifier)
            .ToListAsync(cancellationToken);
        alert.NotificationChannels.AddRange(channels.Select(channel => new AlertNotificationChannel { NotificationChannelIdentifier = channel }));
        context.Set<Alert>().Add(alert);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return AlertSaveStatus.Saved;
    }

    public async Task<AlertSaveStatus> UpdateAsync(long userIdentifier, long alertIdentifier, AlertDraft draft, CancellationToken cancellationToken)
    {
        if (await TrackAsync(userIdentifier, alertIdentifier, cancellationToken) is not { VariantIdentifier: { } variantIdentifier } alert)
        {
            return AlertSaveStatus.AlertNotFound;
        }

        var item = await AlertItemQuery.Build(context, [variantIdentifier]).SingleOrDefaultAsync(cancellationToken);
        if (Check(draft, item) is not AlertSaveStatus.Saved and var refusal)
        {
            return refusal;
        }

        Apply(alert, draft, item!);
        await context.SaveChangesAsync(cancellationToken);
        return AlertSaveStatus.Saved;
    }

    public async Task<IReadOnlyList<AlertListEntry>> ListAsync(long userIdentifier, CancellationToken cancellationToken)
    {
        var alerts = await context.Set<Alert>().AsNoTracking()
            .Where(alert => alert.UserIdentifier == userIdentifier && alert.VariantIdentifier != null)
            .OrderByDescending(alert => alert.Identifier)
            .ToListAsync(cancellationToken);
        var variantIdentifiers = alerts.Select(alert => alert.VariantIdentifier!.Value).Distinct().ToList();
        var items = await AlertItemQuery.Build(context, variantIdentifiers).ToDictionaryAsync(item => item.VariantIdentifier, cancellationToken);
        return alerts.ConvertAll(alert => new AlertListEntry(alert, items.GetValueOrDefault(alert.VariantIdentifier!.Value)));
    }

    public Task<Alert?> FindAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken) =>
        context.Set<Alert>().AsNoTracking().SingleOrDefaultAsync(alert => alert.Identifier == alertIdentifier && alert.UserIdentifier == userIdentifier, cancellationToken);

    public async Task PauseAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken)
    {
        if (await TrackAsync(userIdentifier, alertIdentifier, cancellationToken) is { } alert)
        {
            alert.IsEnabled = false;
            alert.State = AlertState.Paused;
            alert.PauseReason = AlertPauseReason.User;
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task ResumeAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken)
    {
        if (await TrackAsync(userIdentifier, alertIdentifier, cancellationToken) is not { VariantIdentifier: { } variantIdentifier } alert)
        {
            return;
        }

        var item = await AlertItemQuery.Build(context, [variantIdentifier]).SingleOrDefaultAsync(cancellationToken);
        var hasFired = alert.State == AlertState.Triggered;
        Start(alert, item);

        // An alert that did its job waits for the price to go back first; otherwise the same email came again at once.
        var current = alert.PriceBasis == AlertPriceBasis.LowestAsk ? item?.LowestAsk : item?.ReferencePrice;
        if (hasFired && !AlertRule.IsPercentage(alert.ConditionType) && current is { } price && AlertRule.IsMet(alert.ConditionType, alert.ThresholdValue ?? 0m, price))
        {
            alert.IsArmed = false;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken) =>
        context.Set<Alert>().Where(alert => alert.Identifier == alertIdentifier && alert.UserIdentifier == userIdentifier).ExecuteDeleteAsync(cancellationToken);

    public Task<bool> IsEmailStoppedAsync(long userIdentifier, CancellationToken cancellationToken) =>
        context.Set<NotificationChannel>().AnyAsync(
            channel => channel.UserIdentifier == userIdentifier && channel.ChannelType == NotificationChannelType.Email && !channel.IsEnabled,
            cancellationToken);

    public async Task RestartEmailAsync(long userIdentifier, CancellationToken cancellationToken)
    {
        await context.Set<NotificationChannel>()
            .Where(channel => channel.UserIdentifier == userIdentifier && channel.ChannelType == NotificationChannelType.Email && channel.IsVerified)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(channel => channel.IsEnabled, true)
                    .SetProperty(channel => channel.ConsecutiveFailureCount, (byte)0)
                    .SetProperty(channel => channel.DisabledReason, (NotificationChannelDisabledReason?)null),
                cancellationToken);
        await context.Set<Alert>()
            .Where(alert => alert.UserIdentifier == userIdentifier && alert.State == AlertState.ChannelFailed)
            .ExecuteUpdateAsync(update => update.SetProperty(alert => alert.State, AlertState.Active), cancellationToken);
    }

    private static AlertSaveStatus Check(AlertDraft draft, AlertItem? item)
    {
        if (item is null)
        {
            return AlertSaveStatus.ItemNotFound;
        }

        if (draft.Choice is not { } choice)
        {
            return AlertSaveStatus.ConditionInvalid;
        }

        if (!draft.TryReadThreshold(out var threshold))
        {
            return AlertSaveStatus.ThresholdInvalid;
        }

        // A change that is already there is allowed: the alert waits until it has passed and comes back.
        var current = draft.PriceBasis == AlertPriceBasis.LowestAsk ? item.LowestAsk : item.ReferencePrice;
        return !choice.IsPercentage && current is { } price && AlertRule.IsMet(choice.ConditionType, threshold, price)
            ? AlertSaveStatus.AlreadyReached
            : AlertSaveStatus.Saved;
    }

    private void Apply(Alert alert, AlertDraft draft, AlertItem item)
    {
        var choice = draft.Choice!;
        draft.TryReadThreshold(out var threshold);
        alert.ConditionType = choice.ConditionType;
        alert.WindowKey = choice.WindowKey;
        alert.ThresholdValue = threshold;
        alert.PriceBasis = draft.PriceBasis;
        alert.IsRepeating = draft.IsRepeating;
        alert.CooldownMinutes = alertsOptions.Value.RepeatCooldownMinutes;
        Start(alert, item);
    }

    private static void Start(Alert alert, AlertItem? item)
    {
        alert.IsEnabled = true;
        alert.State = AlertState.Active;
        alert.PauseReason = null;
        alert.CooldownEndsAtUtc = null;
        var change = alert.WindowKey == AlertWindowKeys.Days7 ? item?.ChangePercent7Days : item?.ChangePercent24Hours;
        alert.IsArmed = !AlertRule.IsPercentage(alert.ConditionType)
            || change is not { } percent
            || !AlertRule.IsMet(alert.ConditionType, alert.ThresholdValue ?? 0m, percent);
    }

    private Task<Alert?> TrackAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken) =>
        context.Set<Alert>().SingleOrDefaultAsync(alert => alert.Identifier == alertIdentifier && alert.UserIdentifier == userIdentifier, cancellationToken);
}
