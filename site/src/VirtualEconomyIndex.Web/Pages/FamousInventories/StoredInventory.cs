namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>What an inventory held when it was last read: market names and numbers, nothing about the person.</summary>
/// <param name="ReadAtUtc">When Steam was asked.</param>
/// <param name="IsHidden">The person has closed the inventory since; then nothing of it is shown.</param>
/// <param name="Items">How many pieces there are of each market name.</param>
/// <param name="Versions">The pieces among them with a price of their own, such as rubies.</param>
public sealed record StoredInventory(DateTime ReadAtUtc, bool IsHidden, IReadOnlyDictionary<string, int> Items, IReadOnlyList<StoredVersion> Versions);

/// <summary>Pieces of one version of an item.</summary>
public sealed record StoredVersion(string Name, string Version, string Icon, int Quantity)
{
    /// <summary>The key of its price.</summary>
    public string PriceKey => $"{Name} / {Version}";
}
