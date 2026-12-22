#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>Maps Steam's type text of a Team Fortress 2 item (<c>Level 10 Shield</c>) to a top-level category.</summary>
public static class TeamFortress2ItemCategories
{
    private static readonly IReadOnlyList<(string CategoryName, IReadOnlyList<string> Kinds)> Categories =
    [
        ("Cosmetics", ["Hat", "Cosmetic Item", "Badge", "Medal", "Mask", "Headgear", "Helmet", "Glasses", "Costume Piece"]),
        ("Weapons", ["Bat", "Scattergun", "Pistol", "Rocket Launcher", "Shotgun", "Shovel", "Flame Thrower", "Flare Gun", "Fire Axe", "Grenade Launcher", "Stickybomb Launcher", "Bottle", "Sword", "Shield", "Minigun", "Fists", "Wrench", "Revolver", "Knife", "Invis Watch", "Sapper", "Sniper Rifle", "SMG", "Kukri", "Bow", "Syringe Gun", "Medi Gun", "Bonesaw", "Crossbow"]),
        ("Crates and cases", ["Crate", "Case"]),
        ("Keys and tools", ["Key", "Tool", "Paint Can", "Strange Part", "Killstreak Kit", "Strangifier"]),
        ("War paints", ["War Paint"]),
        ("Taunts", ["Taunt", "Special Taunt"]),
    ];

    /// <summary>The category names in a fixed order; the import creates exactly these.</summary>
    public static IReadOnlyList<string> CategoryNames { get; } = [.. Categories.Select(category => category.CategoryName)];

    /// <summary>
    /// The category of the kind that ends the type text, or null for an unknown kind. The counter of a strange weapon
    /// (<c>Strange Rocket Launcher - Kills: 0</c>) is ignored.
    /// </summary>
    public static string? GetCategoryName(string? itemType)
    {
        if (string.IsNullOrWhiteSpace(itemType))
        {
            return null;
        }

        string kindText = itemType.Split(" - ", 2, StringSplitOptions.TrimEntries)[0];
        foreach ((string categoryName, IReadOnlyList<string> kinds) in Categories)
        {
            if (kinds.Any(kind => kindText.Equals(kind, StringComparison.OrdinalIgnoreCase)
                || kindText.EndsWith(" " + kind, StringComparison.OrdinalIgnoreCase)))
            {
                return categoryName;
            }
        }

        return null;
    }
}
