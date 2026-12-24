using System.Globalization;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Analytics.MorningEmail;

/// <summary>Queues the visitors of one day for the owner's own address.</summary>
public sealed class MorningEmailSender(
    VisitorReportReader reader,
    VisitorReportComposer composer,
    MorningEmailAddressStore addressStore,
    INotificationOutboxWriter outboxWriter,
    VirtualEconomyIndexDbContext context,
    TimeProvider timeProvider)
{
    /// <summary>Queues the email of <paramref name="day"/>. False when it was already sent or no address is known.</summary>
    public async Task<bool> SendOnceAsync(DateOnly day, CancellationToken cancellationToken)
    {
        var key = $"morning-email:{day.ToString("O", CultureInfo.InvariantCulture)}";
        return !await outboxWriter.ExistsAsync(key, cancellationToken) && await QueueAsync(day, key, cancellationToken);
    }

    /// <summary>Queues the email of <paramref name="day"/> again, because the owner asked for it now.</summary>
    public Task<bool> SendNowAsync(DateOnly day, CancellationToken cancellationToken) =>
        QueueAsync(day, $"morning-email-now:{timeProvider.GetUtcNow():yyyyMMddHHmmssfff}", cancellationToken);

    private async Task<bool> QueueAsync(DateOnly day, string key, CancellationToken cancellationToken)
    {
        if (await addressStore.ReadAsync(cancellationToken) is not { } address)
        {
            return false;
        }

        var payload = composer.Compose(await reader.ReadAsync(day, day, cancellationToken), VisitorPeriod.Yesterday);
        outboxWriter.Add(new NotificationOutboxRequest(null, NotificationChannelType.Email, address, NotificationTemplateNames.VisitorReport, payload, key));
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
