using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Notifications.Channels.Email;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>Writes the email of a week, shows the owner an example and queues it for the readers.</summary>
public sealed class WeeklyEmailEditor(
    VirtualEconomyIndexDbContext context,
    WeeklyEmailContentReader contentReader,
    WeeklyEmailComposer composer,
    WeeklyWatchlistReader watchlistReader,
    NewsletterTokens tokens,
    INotificationOutboxWriter outboxWriter,
    IOptions<EmailOptions> emailOptions,
    IOptions<NewsletterOptions> options,
    TimeProvider timeProvider)
{
    public const string Edition = "Weekly";

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>The mailbox that gets the example: our own.</summary>
    public string OwnerAddress => emailOptions.Value.ReplyToAddress;

    public DateTime SendAtUtc(NewsletterIssue issue)
    {
        ArgumentNullException.ThrowIfNull(issue);
        return issue.IssueDate.ToDateTime(options.Value.SendAtUtc, DateTimeKind.Utc);
    }

    public Task<NewsletterIssue?> FindNewestAsync(CancellationToken cancellationToken) =>
        context.Set<NewsletterIssue>().Where(issue => issue.Edition == Edition).OrderByDescending(issue => issue.IssueDate).FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountReadersAsync(CancellationToken cancellationToken) => Readers().CountAsync(cancellationToken);

    /// <summary>Writes the email of this date, or writes one that nobody approved again with the prices of now. Null when there is too little to tell.</summary>
    public async Task<NewsletterIssue?> WriteAsync(DateOnly issueDate, CancellationToken cancellationToken)
    {
        if (await contentReader.ReadAsync(cancellationToken) is not { } content)
        {
            return null;
        }

        var issue = await context.Set<NewsletterIssue>().FirstOrDefaultAsync(stored => stored.Edition == Edition && stored.IssueDate == issueDate, cancellationToken);
        if (issue is { State: NewsletterIssueState.Approved or NewsletterIssueState.Sent })
        {
            return issue;
        }

        if (issue is null)
        {
            issue = new NewsletterIssue { IssueDate = issueDate, Edition = Edition };
            context.Set<NewsletterIssue>().Add(issue);
        }

        var draft = composer.Compose(content, Now);
        issue.CreatedAtUtc = Now;
        (issue.Subject, issue.BodyText, issue.BodyHtml) = (draft.Subject, draft.TextBody, draft.HtmlBody);
        issue.State = options.Value.RequireApproval ? NewsletterIssueState.Draft : NewsletterIssueState.Approved;
        await context.SaveChangesAsync(cancellationToken);
        return issue;
    }

    /// <summary>Queues the email for our own mailbox only.</summary>
    public async Task SendExampleAsync(NewsletterIssue issue, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(issue);
        Queue(issue, OwnerAddress, null, [], $"weekly-example:{issue.Identifier}:{Now:yyyyMMddHHmmss}");
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Queues an approved email for the next readers and stores how far it came in the same transaction, so a restart neither skips
    /// nor repeats anybody. Returns the number queued; the email is marked as sent when nobody is left.
    /// </summary>
    public async Task<int> QueueForReadersAsync(NewsletterIssue issue, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(issue);
        var after = issue.LastSentSubscriptionIdentifier ?? 0;
        var readers = await Readers()
            .Where(reader => reader.Identifier > after)
            .OrderBy(reader => reader.Identifier)
            .Take(options.Value.ReadersPerStep)
            .Select(reader => new { reader.Identifier, reader.Email, reader.NormalizedEmail })
            .ToListAsync(cancellationToken);
        var addresses = readers.ConvertAll(reader => reader.NormalizedEmail);

        // By address, so that an account made after the sign-up counts too. An address is an account only after its link was used.
        var accounts = await context.Set<ApplicationUser>().AsNoTracking()
            .Where(user => user.EmailConfirmed && user.Email != null && addresses.Contains(user.Email))
            .Select(user => new { user.Id, Email = user.Email! })
            .ToListAsync(cancellationToken);
        var accountOf = accounts.DistinctBy(account => account.Email, StringComparer.OrdinalIgnoreCase).ToDictionary(account => account.Email, account => account.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var reader in readers)
        {
            long? account = accountOf.TryGetValue(reader.NormalizedEmail, out var identifier) ? identifier : null;
            var watchlist = account is null ? [] : await watchlistReader.ReadAsync(account.Value, cancellationToken);
            Queue(issue, reader.Email, account, watchlist, $"weekly:{issue.Identifier}:{reader.Identifier}");
            issue.LastSentSubscriptionIdentifier = reader.Identifier;
        }

        issue.DeliveredCount = (issue.DeliveredCount ?? 0) + readers.Count;
        if (readers.Count < options.Value.ReadersPerStep)
        {
            (issue.State, issue.SentAtUtc) = (NewsletterIssueState.Sent, Now);
        }

        await context.SaveChangesAsync(cancellationToken);
        return readers.Count;
    }

    public async Task SetStateAsync(NewsletterIssue issue, NewsletterIssueState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(issue);
        issue.State = state;
        await context.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<NewsletterSubscription> Readers() => context.Set<NewsletterSubscription>().AsNoTracking()
        .Where(reader => reader.ListName == NewsletterListName.Weekly && reader.Status == NewsletterSubscriptionStatus.Confirmed);

    private void Queue(NewsletterIssue issue, string address, long? userIdentifier, IReadOnlyList<WeeklyWatchedItem> watchlist, string deduplicationKey) =>
        outboxWriter.Add(new NotificationOutboxRequest(
            userIdentifier,
            NotificationChannelType.Email,
            address,
            NotificationTemplateNames.WeeklyEmail,
            composer.Personalise(
                new WeeklyEmailDraft(issue.Subject, issue.BodyText, issue.BodyHtml),
                watchlist,
                QueryHelpers.AddQueryString(AccountPaths.NewsletterUnsubscribe, NewsletterService.TokenParameter, tokens.Unsubscribe(address, NewsletterListName.Weekly))),
            deduplicationKey));
}
