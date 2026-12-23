using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;

/// <summary>
/// The states of one alert (task ACC-022). A one-time alert that fires is <c>Triggered</c> and done. A repeating alert is
/// disarmed and <c>CoolingDown</c>; it fires again only after its cooldown and after the value has moved back. The event, the
/// messages and the new state are saved in one transaction, and an event exists once per alert and cooldown window.
/// </summary>
internal sealed class AlertTriggerProcessor(
    VirtualEconomyIndexDbContext context,
    INotificationOutboxWriter outboxWriter,
    IPriceTextFormatter formatter,
    IOptions<AlertEvaluationJobOptions> options)
{
    /// <summary>Applies the market state to a tracked alert whose channels are loaded. True when it fired.</summary>
    public async Task<bool> ProcessAsync(Alert alert, AlertMarketState market, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(alert);
        ArgumentNullException.ThrowIfNull(market);

        if (alert.State == AlertState.CoolingDown && alert.CooldownEndsAtUtc <= nowUtc)
        {
            alert.State = AlertState.Active;
            alert.CooldownEndsAtUtc = null;
        }

        var hasFired = false;
        if (AlertObservation.Observe(alert, market) is { } value && alert.ThresholdValue is { } threshold)
        {
            alert.LastObservedValue = value;
            if (!alert.IsArmed && AlertRule.HasMovedBack(alert.ConditionType, threshold, value, options.Value.RearmPercent))
            {
                alert.IsArmed = true;
            }

            if (alert is { State: AlertState.Active, IsArmed: true } && AlertRule.IsMet(alert.ConditionType, threshold, value))
            {
                if (!await IsUnchangedAsync(alert, cancellationToken).ConfigureAwait(false))
                {
                    // Its owner changed it since it was read. The next call reads it again.
                    context.Entry(alert).State = EntityState.Unchanged;
                    return false;
                }

                hasFired = Fire(alert, market, threshold, value, nowUtc);
            }
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return hasFired;
    }

    private Task<bool> IsUnchangedAsync(Alert alert, CancellationToken cancellationToken) =>
        context.Set<Alert>().AsNoTracking().AnyAsync(
            stored => stored.Identifier == alert.Identifier
                && stored.IsEnabled
                && (stored.State == AlertState.Active || stored.State == AlertState.CoolingDown)
                && stored.ConditionType == alert.ConditionType
                && stored.ThresholdValue == alert.ThresholdValue
                && stored.PriceBasis == alert.PriceBasis
                && stored.WindowKey == alert.WindowKey,
            cancellationToken);

    private bool Fire(Alert alert, AlertMarketState market, decimal threshold, decimal value, DateTime nowUtc)
    {
        var channels = alert.NotificationChannels
            .Select(link => link.NotificationChannel)
            .OfType<NotificationChannel>()
            .Where(channel => channel is { IsVerified: true, IsEnabled: true })
            .ToList();
        if (channels.Count == 0)
        {
            alert.State = AlertState.ChannelFailed;
            return false;
        }

        var bucket = new DateTime(nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        context.Set<AlertEvent>().Add(new AlertEvent
        {
            CreatedAtUtc = nowUtc,
            AlertIdentifier = alert.Identifier,
            TriggerBucketUtc = bucket,
            ObservedValue = value,
        });
        var payload = BuildPayload(alert, market, threshold);
        foreach (var channel in channels)
        {
            outboxWriter.Add(new NotificationOutboxRequest(
                alert.UserIdentifier,
                channel.ChannelType,
                channel.Address,
                NotificationTemplateNames.AlertTriggered,
                payload,
                FormattableString.Invariant($"alert:{alert.Identifier}:{bucket:yyyyMMddHHmmss}:{channel.Identifier}")));
        }

        alert.TriggerCount++;
        alert.LastTriggeredAtUtc = nowUtc;
        alert.IsArmed = false;
        if (alert.IsRepeating)
        {
            alert.State = AlertState.CoolingDown;
            alert.CooldownEndsAtUtc = nowUtc.AddMinutes(alert.CooldownMinutes);
        }
        else
        {
            alert.State = AlertState.Triggered;
        }

        return true;
    }

    private AlertTriggeredPayload BuildPayload(Alert alert, AlertMarketState market, decimal threshold)
    {
        var isPercentage = AlertRule.IsPercentage(alert.ConditionType);
        var change = alert.WindowKey == AlertWindowKeys.Days7 ? market.ChangePercent7Days : market.ChangePercent24Hours;
        var lowestAsk = market.LowestAsk(alert.MarketplaceIdentifier);
        return new AlertTriggeredPayload(
            market.ItemName,
            market.ItemPath,
            alert.ConditionType,
            alert.PriceBasis,
            isPercentage ? threshold.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%" : formatter.FormatPrice(threshold, market.CurrencyCode),
            isPercentage ? alert.WindowKey : null,
            market.ReferencePrice is { } price ? formatter.FormatPrice(price, market.CurrencyCode) : null,
            market.ReferencePriceAtUtc,
            change is { } percent ? formatter.FormatChangePercent(percent) : null,
            lowestAsk is null ? null : formatter.FormatPrice(lowestAsk.Price, market.CurrencyCode),
            lowestAsk?.MarketplaceName,
            lowestAsk?.ObservedAtUtc,
            alert.CreatedAtUtc,
            alert.IsRepeating,
            market.PictureAddress);
    }
}
