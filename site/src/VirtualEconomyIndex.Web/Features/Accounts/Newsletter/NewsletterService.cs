using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

internal sealed partial class NewsletterService(
    VirtualEconomyIndexDbContext context,
    NewsletterTokens tokens,
    INotificationOutboxWriter outboxWriter,
    IRateLimitGate rateLimitGate,
    IServiceScopeFactory scopeFactory,
    IOptions<NewsletterOptions> options,
    TimeProvider timeProvider,
    ILogger<NewsletterService> logger) : INewsletterService
{
    public const string TokenParameter = "token";

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<bool> RequestAsync(string address, NewsletterSourceName source, HttpContext httpContext)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ArgumentNullException.ThrowIfNull(httpContext);
        var cancellationToken = httpContext.RequestAborted;
        if (!await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.NewsletterSignUp, RateLimitPartitionKeys.ForNetwork(httpContext), cancellationToken)
            || !await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.NewsletterSignUp, NewsletterTokens.Hash(address), cancellationToken))
        {
            return false;
        }

        var subscription = await context.Set<NewsletterSubscription>()
            .FirstOrDefaultAsync(stored => stored.NormalizedEmail == address && stored.ListName == NewsletterListName.Weekly, cancellationToken);
        if (subscription?.Status == NewsletterSubscriptionStatus.Confirmed)
        {
            return true;
        }

        var (now, token) = (Now, NewsletterTokens.Create());
        if (subscription is null)
        {
            subscription = new NewsletterSubscription
            {
                CreatedAtUtc = now,
                Email = address,
                NormalizedEmail = address,
                ListName = NewsletterListName.Weekly,
                UnsubscribeTokenHash = NewsletterTokens.Hash(tokens.Unsubscribe(address, NewsletterListName.Weekly)),
            };
            context.Set<NewsletterSubscription>().Add(subscription);
        }

        subscription.Status = NewsletterSubscriptionStatus.PendingConfirmation;
        subscription.SourceName = source;
        subscription.ConsentTextVersion = options.Value.ConsentTextVersion;
        subscription.ConfirmationTokenHash = NewsletterTokens.Hash(token);
        subscription.ConfirmationSentAtUtc = now;

        var deduplicationKey = "newsletter-confirmation:" + subscription.ConfirmationTokenHash;
        outboxWriter.Add(new NotificationOutboxRequest(
            null,
            NotificationChannelType.Email,
            address,
            NotificationTemplateNames.NewsletterConfirmation,
            new NewsletterConfirmationPayload(QueryHelpers.AddQueryString(AccountPaths.NewsletterConfirm, TokenParameter, token)),
            deduplicationKey));
        await context.SaveChangesAsync(cancellationToken);

        // After the response, as with a sign-in link. The scheduled job sends it when this fails.
        httpContext.Response.OnCompleted(async () =>
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<INotificationDispatcher>().DispatchOneAsync(deduplicationKey, CancellationToken.None);
            }
#pragma warning disable CA1031 // Nothing may escape after the response; the job sends the message at its next call.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                LogNotSentAtOnce(logger, exception.GetType().Name);
            }
        });
        return true;
    }

    public async Task<bool> CanConfirmAsync(string? token, CancellationToken cancellationToken) =>
        NewsletterTokens.HashOrNull(token) is { } hash && await Pending(hash).AnyAsync(cancellationToken);

    public async Task<bool> ConfirmAsync(string? token, CancellationToken cancellationToken)
    {
        if (NewsletterTokens.HashOrNull(token) is not { } hash)
        {
            return false;
        }

        var now = Now;
        return await Pending(hash).ExecuteUpdateAsync(
            update => update
                .SetProperty(stored => stored.Status, NewsletterSubscriptionStatus.Confirmed)
                .SetProperty(stored => stored.ConfirmedAtUtc, now)
                .SetProperty(stored => stored.UnsubscribedAtUtc, (DateTime?)null)
                .SetProperty(stored => stored.ConfirmationTokenHash, (string?)null),
            cancellationToken) == 1;
    }

    public async Task<bool> IsReaderAsync(string? unsubscribeToken, CancellationToken cancellationToken) =>
        NewsletterTokens.HashOrNull(unsubscribeToken) is { } hash
        && await context.Set<NewsletterSubscription>().AnyAsync(stored => stored.UnsubscribeTokenHash == hash, cancellationToken);

    public async Task<bool> UnsubscribeAsync(string? unsubscribeToken, CancellationToken cancellationToken)
    {
        if (NewsletterTokens.HashOrNull(unsubscribeToken) is not { } hash)
        {
            return false;
        }

        var address = await context.Set<NewsletterSubscription>().AsNoTracking()
            .Where(stored => stored.UnsubscribeTokenHash == hash)
            .Select(stored => stored.Email)
            .SingleOrDefaultAsync(cancellationToken);
        if (address is null)
        {
            return false;
        }

        var now = Now;
        await context.Set<NewsletterSubscription>()
            .Where(stored => stored.UnsubscribeTokenHash == hash && stored.Status != NewsletterSubscriptionStatus.Unsubscribed)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(stored => stored.Status, NewsletterSubscriptionStatus.Unsubscribed)
                    .SetProperty(stored => stored.UnsubscribedAtUtc, now)
                    .SetProperty(stored => stored.ConfirmationTokenHash, (string?)null),
                cancellationToken);
        await context.Set<NotificationOutboxMessage>()
            .Where(message => message.RecipientAddress == address && message.TemplateName == NotificationTemplateNames.WeeklyEmail && message.Status == NotificationOutboxStatus.Pending)
            .ExecuteDeleteAsync(cancellationToken);
        return true;
    }

    public Task<bool> IsSubscribedAsync(string address, CancellationToken cancellationToken) =>
        context.Set<NewsletterSubscription>().AnyAsync(
            stored => stored.NormalizedEmail == address && stored.ListName == NewsletterListName.Weekly && stored.Status == NewsletterSubscriptionStatus.Confirmed,
            cancellationToken);

    public Task StopAsync(string address, CancellationToken cancellationToken) =>
        UnsubscribeAsync(tokens.Unsubscribe(address, NewsletterListName.Weekly), cancellationToken);

    private IQueryable<NewsletterSubscription> Pending(string tokenHash)
    {
        var sentSince = Now.AddHours(-options.Value.ConfirmationExpiryHours);
        return context.Set<NewsletterSubscription>()
            .Where(stored => stored.ConfirmationTokenHash == tokenHash
                && stored.Status == NewsletterSubscriptionStatus.PendingConfirmation
                && stored.ConfirmationSentAtUtc >= sentSince);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "A confirmation of the weekly email was not sent at once ({Reason}); the job sends it.")]
    private static partial void LogNotSentAtOnce(ILogger logger, string reason);
}
