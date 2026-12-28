using System.Globalization;

namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>Counts the pieces on a page of an inventory by their market name.</summary>
internal static class SteamInventoryPageLines
{
    /// <summary>More pieces of one item than anybody owns; a page that a visitor brings can say anything.</summary>
    private const int MaximumQuantity = 100_000;

    public static void Add(SteamInventoryPage page, Dictionary<string, int> quantities, Dictionary<(string Name, string Version, string Icon), int>? versions = null)
    {
        // What can neither be traded nor put on the market can never be sold: medals, gifts, bound items. A piece that only waits for
        // the end of its trade lock is still marketable.
        var names = (page.Descriptions ?? [])
            .Where(description => !string.IsNullOrEmpty(description?.MarketHashName) && (description.Tradable == 1 || description.Marketable == 1))
            .GroupBy(description => (description.ClassIdentifier, description.InstanceIdentifier))
            .ToDictionary(group => group.Key, group => (Name: group.First().MarketHashName!, group.First().Icon));
        foreach (var asset in page.Assets ?? [])
        {
            if (asset is not null
                && names.TryGetValue((asset.ClassIdentifier, asset.InstanceIdentifier), out var item)
                && int.TryParse(asset.Amount, NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
            {
                quantities[item.Name] = Math.Min(MaximumQuantity, quantities.GetValueOrDefault(item.Name) + Math.Min(MaximumQuantity, amount));
                if (versions is not null && SteamInventoryVersions.Of(item.Icon) is { } version)
                {
                    var key = (item.Name, version, item.Icon!);
                    versions[key] = versions.GetValueOrDefault(key) + Math.Min(MaximumQuantity, amount);
                }
            }
        }
    }
}
