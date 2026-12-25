using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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
    IOptions<MorningEmailOptions> options,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Queues the email of <paramref name="day"/>. False when it was already queued, by this or by the owner, or no address is
    /// known. The key is unique in the database, so the email comes once however often the site restarts.
    /// </summary>
    public async Task<bool> SendOnceAsync(DateOnly day, CancellationToken cancellationToken) =>
        await addressStore.ReadAsync(cancellationToken) is { } address && await QueueAsync(day, address, KeyOf(day), cancellationToken);

    /// <summary>
    /// Queues the email of <paramref name="day"/> because the owner asked for it. The first one is the email of that morning, so
    /// none follows by itself. Asked again it comes again, but a second press within <see cref="MorningEmailOptions.RepeatAfterMinutes"/>
    /// to the same address sends nothing.
    /// </summary>
    public async Task SendNowAsync(DateOnly day, CancellationToken cancellationToken)
    {
        if (await addressStore.ReadAsync(cancellationToken) is not { } address || await QueueAsync(day, address, KeyOf(day), cancellationToken))
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var repeatAfter = TimeSpan.FromMinutes(options.Value.RepeatAfterMinutes);
        var recent = now - repeatAfter;
        var isJustSent = await context.Set<NotificationOutboxMessage>().AsNoTracking().AnyAsync(
            message => message.TemplateName == NotificationTemplateNames.VisitorReport && message.RecipientAddress == address && message.CreatedAtUtc > recent,
            cancellationToken);
        if (!isJustSent)
        {
            // Two presses at the same moment get the same key, and the database takes it once.
            var addressMark = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(address)))[..16];
            await QueueAsync(day, address, $"{KeyOf(day)}:again:{addressMark}:{now.Ticks / repeatAfter.Ticks}", cancellationToken);
        }
    }

    private static string KeyOf(DateOnly day) => $"morning-email:{day.ToString("O", CultureInfo.InvariantCulture)}";

    private async Task<bool> QueueAsync(DateOnly day, string address, string key, CancellationToken cancellationToken)
    {
        if (await outboxWriter.ExistsAsync(key, cancellationToken))
        {
            return false;
        }

        var payload = composer.Compose(await reader.ReadAsync(day, day, cancellationToken), VisitorPeriod.Yesterday);
        outboxWriter.Add(new NotificationOutboxRequest(null, NotificationChannelType.Email, address, NotificationTemplateNames.VisitorReport, payload, key));
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            context.ChangeTracker.Clear();
            if (await outboxWriter.ExistsAsync(key, cancellationToken))
            {
                return false; // Another request queued it between the question and the answer.
            }

            throw;
        }
    }
}
