using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.AccountServices.AccountDeletion;

/// <summary>Deletes an account and everything personal that belongs to it, at once (task ACC-031).</summary>
public interface IAccountDeletionService
{
    /// <summary>
    /// In one transaction: deletes the user (channels, alerts, watchlists and portfolios go with it), the messages and
    /// sign-in links of the address, writes the deletion log and queues the confirmation email. False when there is no such user.
    /// </summary>
    Task<bool> DeleteAsync(long userIdentifier, AccountDeletionReason reason, CancellationToken cancellationToken);
}
