namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>Values of the <c>AccountDeletionReason</c> column, stored by name (data model section 0).</summary>
public enum AccountDeletionReason
{
    UserRequest,
    Inactivity,
    OwnerAction,
}
