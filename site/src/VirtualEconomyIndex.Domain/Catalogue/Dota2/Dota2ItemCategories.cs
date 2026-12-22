#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>Maps Steam's type text of a Dota 2 item (a rarity, then the kind) to a top-level category.</summary>
public static class Dota2ItemCategories
{
    private static readonly IReadOnlyList<(string CategoryName, IReadOnlyList<string> Kinds)> Categories =
    [
        ("Wearables", ["Wearable"]),
        ("Bundles", ["Bundle"]),
        ("Treasures", ["Treasure", "Treasure Chest", "Retired Chest", "Treasure Key"]),
        ("Couriers", ["Courier"]),
        ("Wards", ["Ward"]),
        ("Taunts", ["Taunt"]),
        ("Interface", ["HUD Skin", "Loading Screen", "Cursor Pack", "Emoticon", "Emoticon Tool", "Versus Screen", "Multikill Banner"]),
        ("Stickers and player cards", ["Sticker", "Sticker Capsule", "Player Card", "Pennant"]),
        ("Audio", ["Announcer", "Mega-Kill Announcer", "Music"]),
        ("World", ["Terrain", "Weather Effect", "Emblem", "Towers", "Creeps", "Ancient"]),
        ("Gems and tools", ["Gem", "Gem / Rune", "Tool"]),
    ];

    /// <summary>The category names in a fixed order; the import creates exactly these.</summary>
    public static IReadOnlyList<string> CategoryNames { get; } = [.. Categories.Select(category => category.CategoryName)];

    /// <summary>The category of the kind that ends the type text (<c>Rare Wearable</c>), or null for an unknown kind.</summary>
    public static string? GetCategoryName(string? itemType)
    {
        if (string.IsNullOrWhiteSpace(itemType))
        {
            return null;
        }

        foreach ((string categoryName, IReadOnlyList<string> kinds) in Categories)
        {
            if (kinds.Any(kind => itemType.Equals(kind, StringComparison.OrdinalIgnoreCase)
                || itemType.EndsWith(" " + kind, StringComparison.OrdinalIgnoreCase)))
            {
                return categoryName;
            }
        }

        return null;
    }
}
