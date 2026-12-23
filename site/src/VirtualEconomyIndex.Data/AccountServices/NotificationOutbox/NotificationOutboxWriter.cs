using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

internal sealed class NotificationOutboxWriter(VirtualEconomyIndexDbContext context, TimeProvider timeProvider) : INotificationOutboxWriter
{
    internal const int MaximumTemplateNameLength = 64;
    internal const int MaximumDeduplicationKeyLength = 190;

    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web);

    public void Add(NotificationOutboxRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.RecipientAddress);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.TemplateName);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DeduplicationKey);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(request.TemplateName.Length, MaximumTemplateNameLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(request.DeduplicationKey.Length, MaximumDeduplicationKeyLength);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        context.Set<NotificationOutboxMessage>().Add(new NotificationOutboxMessage
        {
            CreatedAtUtc = now,
            UserIdentifier = request.UserIdentifier,
            ChannelType = request.ChannelType,
            RecipientAddress = request.RecipientAddress,
            TemplateName = request.TemplateName,
            PayloadJson = JsonSerializer.Serialize(request.Payload, PayloadOptions),
            DeduplicationKey = request.DeduplicationKey,
            Status = NotificationOutboxStatus.Pending,
            NextAttemptAtUtc = request.NotBeforeUtc ?? now,
        });
    }

    public Task<bool> ExistsAsync(string deduplicationKey, CancellationToken cancellationToken) =>
        context.Set<NotificationOutboxMessage>().AsNoTracking().AnyAsync(message => message.DeduplicationKey == deduplicationKey, cancellationToken);
}
