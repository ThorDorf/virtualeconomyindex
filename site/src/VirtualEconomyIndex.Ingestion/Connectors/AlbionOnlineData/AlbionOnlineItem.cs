namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>One item of Albion Online that is traded on the markets, from <c>AlbionOnlineItems.json</c>.</summary>
/// <param name="Identifier">The identifier of the game without the enchantment, for example "T4_BAG".</param>
/// <param name="Name">The English name.</param>
/// <param name="Category">The category of our lists, for example "Bags and capes".</param>
/// <param name="Tier">1 to 8, or null for an item without a tier.</param>
/// <param name="Enchantments">The enchantment levels that are traded, lowest first; only 0 for an item that cannot be enchanted.</param>
public sealed record AlbionOnlineItem(string Identifier, string Name, string Category, int? Tier, IReadOnlyList<int> Enchantments)
{
    /// <summary>The identifier the source uses for one enchantment level, for example "T4_BAG@2".</summary>
    public string GetExternalIdentifier(int enchantment) =>
        enchantment == 0 ? Identifier : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Identifier}@{enchantment}");
}
