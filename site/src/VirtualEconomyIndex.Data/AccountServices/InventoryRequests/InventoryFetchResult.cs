using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

/// <summary>A requested inventory read that has not expired.</summary>
/// <param name="State">How far it is.</param>
/// <param name="SteamIdentifier">The profile, or null while only its name is known.</param>
/// <param name="ProfileName">The name still to be resolved; null once the read has ended.</param>
/// <param name="CompletedAtUtc">When the read ended.</param>
/// <param name="Lines">What the inventory holds; empty unless the state is <see cref="InventoryImportStatus.Done"/>.</param>
public sealed record InventoryFetchResult(
    InventoryImportStatus State,
    string? SteamIdentifier,
    string? ProfileName,
    DateTime? CompletedAtUtc,
    IReadOnlyList<InventoryLine> Lines);
