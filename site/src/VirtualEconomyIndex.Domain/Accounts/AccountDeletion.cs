namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>account_deletions</c> table (data model section 2.5 or 2.6).</summary>
public sealed class AccountDeletion
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long UserIdentifier { get; set; }

    public DateTime DeletedAtUtc { get; set; }

    public AccountDeletionReason Reason { get; set; }
}
