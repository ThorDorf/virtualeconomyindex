#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The top-level categories of Guild Wars 2, from the item types of the game.</summary>
public static class GuildWars2Categories
{
    private const string Other = "Other items";

    private static readonly Dictionary<string, string> NamesByType = new(StringComparer.Ordinal)
    {
        ["CraftingMaterial"] = "Crafting materials",
        ["Trophy"] = "Trophies and rare materials",
        ["Weapon"] = "Weapons",
        ["Armor"] = "Armor",
        ["Back"] = "Back items",
        ["Trinket"] = "Trinkets",
        ["UpgradeComponent"] = "Runes, sigils and upgrades",
        ["Relic"] = "Relics",
        ["Consumable"] = "Food, dyes and consumables",
        ["Container"] = "Containers",
        ["MiniPet"] = "Miniatures",
        ["Bag"] = "Bags",
        ["Gathering"] = "Gathering tools",
        ["Gizmo"] = "Gizmos",
    };

    /// <summary>In the order of the lists.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. NamesByType.Values, Other];

    public static string GetCategoryName(string itemType) => NamesByType.GetValueOrDefault(itemType, Other);
}
