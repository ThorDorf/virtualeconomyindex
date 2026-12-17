namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>Values of the <c>InventoryImportStatus</c> column, stored by name (data model section 0).</summary>
public enum InventoryImportStatus
{
    Queued,
    Fetching,
    Done,
    PrivateInventory,
    NotFound,
    SourceUnavailable,
    Failed,
}
