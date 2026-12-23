namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>Reads public Steam profiles and inventories without a key, a sign-in or a cookie (task ACC-035).</summary>
public interface ISteamInventoryClient
{
    /// <summary>The public inventory of a profile in one game. Items without a market name are left out.</summary>
    /// <exception cref="ArgumentException">The game has no entry in <see cref="SteamInventoryOptions.Games"/>.</exception>
    Task<SteamInventoryFetchResult> FetchAsync(string steamIdentifier, string gameSlug, CancellationToken cancellationToken);

    /// <summary>The identifier of the profile with the custom address <c>/id/{profileName}</c>.</summary>
    Task<SteamProfileLookupResult> ResolveProfileNameAsync(string profileName, CancellationToken cancellationToken);
}
