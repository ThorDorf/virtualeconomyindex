#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// The top-level categories of Team Fortress 2. Half of Waxpeer's price list has a kind (<c>Primary weapon</c>, seen 2026-12-22);
/// for the rest the name tells it where it can. A name that does not (<c>Punk's Pomp</c>) has no category.
/// </summary>
public static class TeamFortress2ItemCategories
{
    private static readonly IReadOnlyList<(string CategoryName, IReadOnlyList<string> Kinds)> Categories =
    [
        ("Cosmetics", ["Cosmetic", "Hat", "Cosmetic Item", "Badge", "Medal", "Mask", "Headgear", "Helmet", "Glasses", "Costume Piece"]),
        ("Weapons", ["Weapon", "Secondary PDA", "Building", "Bat", "Scattergun", "Pistol", "Rocket Launcher", "Shotgun", "Shovel", "Flame Thrower", "Flare Gun", "Fire Axe", "Grenade Launcher", "Stickybomb Launcher", "Bottle", "Sword", "Shield", "Minigun", "Fists", "Wrench", "Revolver", "Knife", "Invis Watch", "Sapper", "Sniper Rifle", "SMG", "Kukri", "Bow", "Syringe Gun", "Medi Gun", "Bonesaw", "Crossbow"]),
        ("Crates and cases", ["Crate", "Case", "Munition"]),
        ("Keys and tools", ["Key", "Tool", "Paint Can", "Strange Part", "Killstreak Kit", "Kit Fabricator", "Kit", "Recipe", "Festivizer", "Strangifier"]),
        ("War paints", ["War Paint"]),
        ("Taunts", ["Taunt", "Taunt 1", "Special Taunt", "Unusualifier"]),
    ];

    /// <summary>The category names in a fixed order; the import creates exactly these.</summary>
    public static IReadOnlyList<string> CategoryNames { get; } = [.. Categories.Select(category => category.CategoryName)];

    /// <summary>Tells the category from a part of the name, first match first: a painted weapon has a wear, and so has a war paint.</summary>
    private static readonly IReadOnlyList<(string CategoryName, IReadOnlyList<string> Parts)> NameParts =
    [
        ("Taunts", ["Taunt: "]),
        ("War paints", [" War Paint"]),
        ("Crates and cases", [" Crate Series #", " Munition Series #"]),
        ("Keys and tools", ["Strange Part: ", " Kit Fabricator"]),
    ];

    private static readonly IReadOnlyList<string> WeaponNameParts =
        ["Killstreak ", "Botkiller ", "Australium ", "Festive ", "Festivized ", "(Factory New)", "(Minimal Wear)", "(Field-Tested)", "(Well-Worn)", "(Battle Scarred)"];

    /// <summary>These qualities of an item that is no taunt and no weapon belong to things that are worn.</summary>
    private static readonly IReadOnlyList<string> CosmeticNameStarts = ["Unusual ", "Haunted "];

    /// <summary>The category by the source's kind, else by the name, or null when neither tells it.</summary>
    public static string? GetCategoryName(string itemName, string? itemKind)
    {
        ArgumentNullException.ThrowIfNull(itemName);

        return (itemKind is null ? null : FindByEnding(itemKind)) ?? FindByPart(itemName) ?? FindByEnding(itemName)
            ?? (WeaponNameParts.Any(part => itemName.Contains(part, StringComparison.Ordinal)) ? "Weapons" : null)
            ?? (CosmeticNameStarts.Any(start => itemName.StartsWith(start, StringComparison.Ordinal)) ? "Cosmetics" : null);
    }

    private static string? FindByPart(string itemName) =>
        NameParts.FirstOrDefault(entry => entry.Parts.Any(part => itemName.Contains(part, StringComparison.Ordinal))).CategoryName;

    private static string? FindByEnding(string text)
    {
        foreach ((string categoryName, IReadOnlyList<string> kinds) in Categories)
        {
            if (kinds.Any(kind => text.Equals(kind, StringComparison.OrdinalIgnoreCase)
                || text.EndsWith(" " + kind, StringComparison.OrdinalIgnoreCase)))
            {
                return categoryName;
            }
        }

        return null;
    }
}
