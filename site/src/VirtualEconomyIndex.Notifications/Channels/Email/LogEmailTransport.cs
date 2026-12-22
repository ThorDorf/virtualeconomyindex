using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Channels.Email;

/// <summary>For development and tests: sends nothing, logs that it was called and keeps the last <see cref="Capacity"/> messages in memory.</summary>
public sealed partial class LogEmailTransport(ILogger<LogEmailTransport> logger) : IEmailTransport
{
    private const int Capacity = 50;

    private readonly ConcurrentQueue<NotificationMessage> messages = new();

    /// <summary>The kept messages, oldest first.</summary>
    public IReadOnlyList<NotificationMessage> Messages => [.. messages];

    public Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        messages.Enqueue(message);
        while (messages.Count > Capacity)
        {
            messages.TryDequeue(out _);
        }

        LogNotSent(logger, message.TextBody.Length);
        return Task.FromResult(NotificationSendResult.Sent);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Email of {TextLength} characters kept in memory and not sent, because Email:Provider is Log.")]
    private static partial void LogNotSent(ILogger logger, int textLength);
}
