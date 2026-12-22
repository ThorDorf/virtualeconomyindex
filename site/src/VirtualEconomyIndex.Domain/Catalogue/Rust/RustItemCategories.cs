#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// The top-level categories of Rust. Steam's type text does not say what a skin is for, so the category comes from the
/// item name; a name that does not say it (for example <c>Big Grin</c>) has no category.
/// </summary>
public static class RustItemCategories
{
    private static readonly IReadOnlyList<(string CategoryName, IReadOnlyList<string> Phrases)> Categories =
    [
        ("Weapons", ["AK47", "AK-47", "Assault Rifle", "LR300", "LR-300", "Bolt Rifle", "Bolt Action Rifle", "Semi-Automatic Rifle", "SAR", "Custom SMG", "SMG", "MP5", "MP5A4", "Thompson", "Python", "Revolver", "Semi-Automatic Pistol", "SAP", "P250", "P2", "Pump Shotgun", "Double Barrel Shotgun", "DBS", "Waterpipe Shotgun", "Eoka", "Crossbow", "Hunting Bow", "Rocket Launcher", "Longsword", "Salvaged Sword", "Combat Knife", "Bone Knife", "Mace", "Satchel Charge", "F1 Grenade", "L96", "M249", "M39"]),
        ("Clothing and armour", ["Hoodie", "Pants", "Jacket", "Shirt", "Tshirt", "T-Shirt", "Longsleeve", "Shorts", "Boots", "Gloves", "Poncho", "Bandana", "Balaclava", "Cap", "Beenie", "Beanie", "Boonie Hat", "Helmet", "Facemask", "Chestplate", "Chest Plate", "Roadsign Vest", "Roadsign Kilt", "Kilt", "Hide Halterneck", "Burlap Headwrap"]),
        ("Building and furniture", ["Door", "Rug", "Box", "Locker", "Fridge", "Furnace", "Sleeping Bag", "Chair", "Table", "Barricade", "Vending Machine", "Water Purifier", "Reactive Target"]),
        ("Harvesting tools", ["Hatchet", "Pickaxe", "Pick Axe", "Hammer", "Rock", "Jackhammer"]),
    ];

    /// <summary>The category names in a fixed order; the import creates exactly these.</summary>
    public static IReadOnlyList<string> CategoryNames { get; } = [.. Categories.Select(category => category.CategoryName)];

    /// <summary>The category of the item kind that ends the name (for example <c>Blackout Hoodie</c>), or null.</summary>
    public static string? GetCategoryName(string itemName)
    {
        ArgumentNullException.ThrowIfNull(itemName);

        foreach ((string categoryName, IReadOnlyList<string> phrases) in Categories)
        {
            if (phrases.Any(phrase => itemName.Equals(phrase, StringComparison.OrdinalIgnoreCase)
                || itemName.EndsWith(" " + phrase, StringComparison.OrdinalIgnoreCase)))
            {
                return categoryName;
            }
        }

        return null;
    }
}
