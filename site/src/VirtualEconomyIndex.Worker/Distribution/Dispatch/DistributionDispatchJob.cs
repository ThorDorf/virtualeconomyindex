using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.Dispatch;

/// <summary>
/// Sends the waiting posts and is the one place that applies the switches and limits (task GRO-004): at most one post per
/// channel and call. A post is marked as failed before it is sent and as sent afterwards, so a recycle in between can lose
/// a post but never publish it twice.
/// </summary>
public sealed partial class DistributionDispatchJob(
    IDistributionPostStore store,
    DistributionImageStore images,
    IEnumerable<IDistributionChannelAdapter> adapters,
    IHttpClientFactory clients,
    IOptions<DistributionOptions> options,
    TimeProvider timeProvider,
    ILogger<DistributionDispatchJob> logger) : IBackgroundJob
{
    internal const string Interrupted = "Interrupted while sending";

    private const int MaximumErrorLength = 500;

    private const string DefaultLinkTitle = "See the live price";

    public string Name => nameof(DistributionDispatchJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!options.Value.Enabled || await store.IsPausedAsync(cancellationToken).ConfigureAwait(false))
        {
            return JobStepResult.Completed(0, 0, "paused");
        }

        var limits = options.Value.Limits;
        var adapterOf = adapters.ToDictionary(adapter => adapter.ChannelName, StringComparer.Ordinal);
        var sentCount = 0;
        var failedCount = 0;
        foreach (var waiting in (await store.GetDueAsync(timeProvider.GetUtcNow().UtcDateTime, cancellationToken).ConfigureAwait(false)).GroupBy(post => post.ChannelName))
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            if (now.AddSeconds(limits.RequestTimeoutSeconds) > context.DeadlineUtc)
            {
                break;
            }

            var sentToday = await store.CountSentSinceAsync(waiting.Key, now.Date, cancellationToken).ConfigureAwait(false);
            var lastSentAt = await store.GetLastSentAtAsync(waiting.Key, cancellationToken).ConfigureAwait(false);
            var next = NextToSend(waiting, now, sentToday, lastSentAt);
            await store.SaveAsync(cancellationToken).ConfigureAwait(false);
            if (next is null)
            {
                continue;
            }

            if (await SendAsync(next, adapterOf.GetValueOrDefault(next.ChannelName), cancellationToken).ConfigureAwait(false))
            {
                sentCount++;
            }
            else
            {
                failedCount++;
            }
        }

        return JobStepResult.Completed(sentCount, failedCount, string.Create(CultureInfo.InvariantCulture, $"{sentCount} posts sent, {failedCount} not"));
    }

    /// <summary>Cancels the posts that may no longer go out and returns the first that may go now.</summary>
    private DistributionPost? NextToSend(IEnumerable<DistributionPost> waiting, DateTime now, int sentToday, DateTime? lastSentAt)
    {
        var limits = options.Value.Limits;
        DistributionPost? next = null;
        foreach (var post in waiting)
        {
            var reason = !options.Value.IsChannelEnabled(post.ChannelName) ? "Disabled"
                : now > post.ScheduledAtUtc.AddMinutes(limits.MaximumDelayMinutes) ? "Expired"
                : sentToday >= (options.Value.Channels[post.ChannelName].MaximumPostsPerDay ?? limits.MaximumPostsPerChannelPerDay) ? "DailyLimit"
                : null;
            if (reason is not null)
            {
                post.State = DistributionPostState.Cancelled;
                post.LastError = reason;
            }
            else
            {
                next ??= post;
            }
        }

        return lastSentAt is { } last && now < last.AddMinutes(limits.MinimumMinutesBetweenPosts) ? null : next;
    }

    private async Task<bool> SendAsync(DistributionPost post, IDistributionChannelAdapter? adapter, CancellationToken cancellationToken)
    {
        post.AttemptCount++;
        post.State = DistributionPostState.Failed;
        post.LastError = Interrupted;
        await store.SaveAsync(cancellationToken).ConfigureAwait(false);

        var result = await TrySendAsync(post, adapter, cancellationToken).ConfigureAwait(false);
        if (result.Succeeded)
        {
            post.State = DistributionPostState.Sent;
            post.SentAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            post.ExternalPostIdentifier = result.PlatformPostIdentifier;
            post.LastError = null;
            LogSent(logger, post.Identifier, post.ChannelName, post.PostType);
        }
        else
        {
            post.State = result.CanRetry && post.AttemptCount < options.Value.Limits.MaximumAttempts ? DistributionPostState.Draft : DistributionPostState.Failed;
            post.LastError = result.Error![..Math.Min(result.Error!.Length, MaximumErrorLength)];
            LogFailed(logger, post.Identifier, post.ChannelName, post.PostType, post.LastError);
        }

        // The post is out: a call that is stopped now must still be able to write that down.
        await store.SaveAsync(CancellationToken.None).ConfigureAwait(false);
        return result.Succeeded;
    }

    private async Task<ChannelSendResult> TrySendAsync(DistributionPost post, IDistributionChannelAdapter? adapter, CancellationToken cancellationToken)
    {
        if (adapter is not { IsConfigured: true })
        {
            return ChannelSendResult.NotConfirmed("The channel has no login");
        }

        if (await images.ReadAsync(post.ImageFileName, cancellationToken).ConfigureAwait(false) is not { } image)
        {
            return ChannelSendResult.NotConfirmed("The picture is missing");
        }

        try
        {
            if (await StatusOfPageAsync(post.TargetUrl!, cancellationToken).ConfigureAwait(false) is { } status and not HttpStatusCode.OK)
            {
                return ChannelSendResult.NotYet($"The page answered {(int)status}");
            }

            return await adapter.SendAsync(new ChannelPost(post.Text, post.TargetUrl!, image, post.AlternativeText ?? string.Empty, post.ReplyText ?? string.Empty, post.LinkTitle ?? DefaultLinkTitle), cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            return ChannelSendResult.NotConfirmed($"{post.ChannelName} could not be reached: {exception.HttpRequestError}");
        }
        catch (OperationCanceledException)
        {
            return ChannelSendResult.NotConfirmed($"{post.ChannelName} did not answer in time");
        }
        catch (JsonException)
        {
            return ChannelSendResult.NotConfirmed($"{post.ChannelName} gave an answer that could not be read");
        }
    }

    /// <summary>
    /// A link that leads nowhere is worse than no post. Null when the server cannot reach its own address, which some hosts do
    /// not allow: this job runs inside the site, so the site is up, and the post may go.
    /// </summary>
    private async Task<HttpStatusCode?> StatusOfPageAsync(string address, CancellationToken cancellationToken)
    {
        try
        {
            using var client = clients.CreateClient(DistributionDispatchServiceCollectionExtensions.TargetPageClientName);
            using var page = await client.GetAsync(new Uri(address), HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            return page.StatusCode;
        }
        catch (Exception exception) when (exception is HttpRequestException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null;
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Post {PostIdentifier} was sent to {ChannelName} ({PostType}).")]
    private static partial void LogSent(ILogger logger, long postIdentifier, string channelName, string postType);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Post {PostIdentifier} was not sent to {ChannelName} ({PostType}): {Error}.")]
    private static partial void LogFailed(ILogger logger, long postIdentifier, string channelName, string postType, string error);
}
