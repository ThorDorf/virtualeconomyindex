#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// The top-level categories of Rust. Waxpeer's price list names the kind of most items (<c>Metal Facemask</c>) and a wide group of
/// nearly all (<c>Weapon</c>, <c>Clothing</c>, <c>Armor</c>, <c>Misc</c>; seen 2026-12-22). The kind or the end of the name decides,
/// because tools stand in the group of the weapons; the group decides for the rest.
/// </summary>
public static class RustItemCategories
{
    private static readonly IReadOnlyList<(string CategoryName, IReadOnlyList<string> Phrases)> Categories =
    [
        ("Harvesting tools", ["Hatchet", "Pickaxe", "Pick Axe", "Hammer", "Rock", "Jackhammer", "Salvaged Icepick", "Salvaged Axe"]),
        ("Weapons", ["AR", "LR", "HMLMG", "SKS", "Nailgun", "Satchel Explosives", "AK47", "AK-47", "Assault Rifle", "LR300", "LR-300", "Bolt Rifle", "Bolt Action Rifle", "Semi-Automatic Rifle", "SAR", "Custom SMG", "SMG", "MP5", "MP5A4", "Thompson", "Python", "Revolver", "Semi-Automatic Pistol", "SAP", "P250", "P2", "Pump Shotgun", "Double Barrel Shotgun", "DBS", "Waterpipe Shotgun", "Eoka", "Crossbow", "Hunting Bow", "Rocket Launcher", "Longsword", "Salvaged Sword", "Combat Knife", "Bone Knife", "Mace", "Satchel Charge", "F1 Grenade", "L96", "M249", "M39"]),
        ("Clothing and armour", ["Backpack", "Hoodie", "Pants", "Jacket", "Shirt", "Tshirt", "T-Shirt", "Longsleeve", "Shorts", "Boots", "Gloves", "Poncho", "Bandana", "Balaclava", "Cap", "Beenie", "Beanie", "Boonie Hat", "Helmet", "Facemask", "Chestplate", "Chest Plate", "Roadsign Vest", "Roadsign Kilt", "Kilt", "Hide Halterneck", "Burlap Headwrap"]),
        ("Building and furniture", ["Door", "Rug", "Box", "Locker", "Fridge", "Furnace", "Sleeping Bag", "Chair", "Table", "Barricade", "Vending Machine", "Water Purifier", "Reactive Target", "Ladder Hatch", "Turret", "Bed", "BBQ", "Barbeque"]),
    ];

    private static readonly IReadOnlyDictionary<string, string> CategoryNamesBySourceGroup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Weapon"] = "Weapons",
        ["Clothing"] = "Clothing and armour",
        ["Armor"] = "Clothing and armour",
        ["Misc"] = "Building and furniture",
    };

    /// <summary>The category names in a fixed order; the import creates exactly these.</summary>
    public static IReadOnlyList<string> CategoryNames { get; } = [.. Categories.Select(category => category.CategoryName)];

    /// <summary>The category by the kind, then by the kind that ends the name (<c>Blackout Hoodie</c>), then by the source's group, or null.</summary>
    public static string? GetCategoryName(string itemName, string? itemKind, string? sourceGroup)
    {
        ArgumentNullException.ThrowIfNull(itemName);

        return (itemKind is null ? null : FindByEnding(itemKind))
            ?? FindByEnding(itemName)
            ?? (sourceGroup is null ? null : CategoryNamesBySourceGroup.GetValueOrDefault(sourceGroup));
    }

    private static string? FindByEnding(string text)
    {
        foreach ((string categoryName, IReadOnlyList<string> phrases) in Categories)
        {
            if (phrases.Any(phrase => text.Equals(phrase, StringComparison.OrdinalIgnoreCase)
                || text.EndsWith(" " + phrase, StringComparison.OrdinalIgnoreCase)))
            {
                return categoryName;
            }
        }

        return null;
    }
}
