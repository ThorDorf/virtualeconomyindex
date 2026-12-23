using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using AccountDeletionEntry = VirtualEconomyIndex.Domain.Accounts.AccountDeletion;

namespace VirtualEconomyIndex.Data.AccountServices.AccountDeletion;

internal sealed class AccountDeletionService(
    VirtualEconomyIndexDbContext context,
    INotificationOutboxWriter outboxWriter,
    TimeProvider timeProvider) : IAccountDeletionService
{
    public async Task<bool> DeleteAsync(long userIdentifier, AccountDeletionReason reason, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var user = await context.Set<ApplicationUser>().AsNoTracking()
            .Where(candidate => candidate.Id == userIdentifier)
            .Select(candidate => new { candidate.Email, candidate.EmailConfirmed })
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        if (user is null)
        {
            return false;
        }

        // The rows would only lose their user; they still hold the address, so they go with the account.
        await context.Set<NotificationOutboxMessage>()
            .Where(message => message.UserIdentifier == userIdentifier || (user.Email != null && message.RecipientAddress == user.Email))
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        if (user.Email is { } address)
        {
            await context.Set<MagicLinkToken>().Where(token => token.Email == address).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }

        // Who deletes the account wants no more email. The row stays as proof of the consent.
        await context.Set<NewsletterSubscription>()
            .Where(subscription => (subscription.UserIdentifier == userIdentifier || (user.Email != null && subscription.NormalizedEmail == user.Email)) && subscription.Status != NewsletterSubscriptionStatus.Unsubscribed)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(subscription => subscription.Status, NewsletterSubscriptionStatus.Unsubscribed)
                    .SetProperty(subscription => subscription.ConfirmationTokenHash, (string?)null)
                    .SetProperty(subscription => subscription.UnsubscribedAtUtc, timeProvider.GetUtcNow().UtcDateTime),
                cancellationToken)
            .ConfigureAwait(false);

        await context.Set<ApplicationUser>().Where(candidate => candidate.Id == userIdentifier).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        context.Set<AccountDeletionEntry>().Add(new AccountDeletionEntry
        {
            CreatedAtUtc = now,
            UserIdentifier = userIdentifier,
            DeletedAtUtc = now,
            Reason = reason,
        });
        if (user is { Email: { } confirmedAddress, EmailConfirmed: true })
        {
            outboxWriter.Add(new NotificationOutboxRequest(
                null,
                NotificationChannelType.Email,
                confirmedAddress,
                NotificationTemplateNames.AccountDeleted,
                new { },
                $"account-deleted:{userIdentifier}"));
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
