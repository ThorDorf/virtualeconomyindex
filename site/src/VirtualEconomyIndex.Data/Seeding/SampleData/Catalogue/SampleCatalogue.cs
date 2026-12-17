using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Slugs;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// The sample catalogue of data model section 5 as collection literals: 10 categories, 5 rarities, 40 items
/// (24 weapon skins, 2 knives, 5 stickers, 3 cases, 2 keys, 2 agents, 2 charms), 3 containers, 2 collections,
/// 4 marketplaces and 2 indexes. Item names are real Counter-Strike 2 names; prices and release dates are sample values.
/// </summary>
internal static class SampleCatalogue
{
    public const string GameSlug = "cs2";

    public const string UnitedStatesDollarCode = "USD";

    /// <summary>The published tier odds the container odds cite (verified in DAT-021).</summary>
    public const string RarityOddsSourceUrl = "https://www.csgo.com.cn/news/gamebroad/20170911/206155.shtml";

    /// <summary>Probability that a case drop is StatTrak, where the case offers it (product specification section 4.1).</summary>
    public const decimal StatTrakProbability = 0.10m;

    /// <summary>Number of days between the base date of the indexes and the anchor time.</summary>
    public const int IndexBaseDateDaysBeforeNow = 120;

    public const decimal IndexBaseValue = 1000m;

    private const decimal StatTrakPriceFactor = 2.5m;

    public static IReadOnlyList<SampleRarity> Rarities { get; } =
    [
        new("MilSpec", "Mil-Spec", "#4b69ff"),
        new("Restricted", "Restricted", "#8847ff"),
        new("Classified", "Classified", "#d32ce6"),
        new("Covert", "Covert", "#eb4b4b"),
        new("RareSpecialItem", "Rare Special Item", "#ffd700"),
    ];

    /// <summary>Tier probabilities of a case as fractions, in the order of <see cref="Rarities"/> (79.92, 15.98, 3.20, 0.64 and 0.26 percent).</summary>
    public static IReadOnlyDictionary<string, decimal> RarityOdds { get; } = new Dictionary<string, decimal>
    {
        ["MilSpec"] = 0.7992m,
        ["Restricted"] = 0.1598m,
        ["Classified"] = 0.0320m,
        ["Covert"] = 0.0064m,
        ["RareSpecialItem"] = 0.0026m,
    };

    /// <summary>Parents come before their children.</summary>
    public static IReadOnlyList<SampleCategory> Categories { get; } =
    [
        new("rifles", "Rifles", "WeaponSkin"),
        new("rifles/ak-47", "AK-47", "WeaponSkin"),
        new("pistols", "Pistols", "WeaponSkin"),
        new("pistols/glock-18", "Glock-18", "WeaponSkin"),
        new("smgs", "SMGs", "WeaponSkin"),
        new("knives", "Knives", "Knife"),
        new("stickers", "Stickers", "Sticker"),
        new("agents", "Agents", "Agent"),
        new("charms", "Charms", "Charm"),
        new("containers", "Containers", null),
    ];

    public static IReadOnlyList<SampleItem> Items { get; } =
    [
        // Contents of the Kilowatt Case.
        Skin("Dual Berettas", "Hideout", "pistols", "MilSpec", 0.07m, 1.00m, 0.12m, Date(2025, 2, 6)),
        Skin("SSG 08", "Dragonfire", "rifles", "MilSpec", 0.07m, 1.00m, 0.15m, Date(2025, 2, 6)),
        Skin("Glock-18", "Block-18", "pistols/glock-18", "Restricted", 0.00m, 0.45m, 0.45m, Date(2025, 2, 6)),
        Skin("M4A4", "Etch Lord", "rifles", "Classified", 0.00m, 0.45m, 4.20m, Date(2025, 2, 6)),
        Skin("AK-47", "Inheritance", "rifles/ak-47", "Covert", 0.00m, 0.50m, 78.00m, Date(2025, 2, 6)),

        // Contents of the Operation Phoenix Weapon Case.
        Skin("MAC-10", "Heat", "smgs", "MilSpec", 0.10m, 0.70m, 0.10m, Date(2014, 2, 20)),
        Skin("Tec-9", "Sandstorm", "pistols", "MilSpec", 0.00m, 0.38m, 0.14m, Date(2014, 2, 20)),
        Skin("P90", "Trigon", "smgs", "Restricted", 0.10m, 0.70m, 0.60m, Date(2014, 2, 20)),
        Skin("FAMAS", "Sergeant", "rifles", "Restricted", 0.00m, 0.45m, 0.55m, Date(2014, 2, 20)),
        Skin("AK-47", "Redline", "rifles/ak-47", "Classified", 0.10m, 0.70m, 31.00m, Date(2014, 2, 20)),
        Skin("AWP", "Asiimov", "rifles", "Covert", 0.18m, 1.00m, 52.00m, Date(2014, 2, 20)),

        // Contents of the Recoil Case.
        Skin("Galil AR", "Destroyer", "rifles", "MilSpec", 0.00m, 0.15m, 0.10m, Date(2022, 7, 1)),
        Skin("MP7", "Mischief", "smgs", "MilSpec", 0.38m, 1.00m, 0.08m, Date(2022, 7, 1)),
        Skin("P250", "Visions", "pistols", "Restricted", 0.00m, 0.45m, 0.35m, Date(2022, 7, 1)),
        Skin("UMP-45", "Roadblock", "smgs", "Restricted", 0.00m, 0.45m, 0.50m, Date(2022, 7, 1)),
        Skin("M4A1-S", "Cyrex", "rifles", "Classified", 0.00m, 0.80m, 14.00m, Date(2022, 7, 1)),
        Skin("M4A1-S", "Printstream", "rifles", "Covert", 0.00m, 0.80m, 65.00m, Date(2022, 7, 1)),

        // Skins that are in no container.
        Skin("AK-47", "Slate", "rifles/ak-47", "MilSpec", 0.00m, 0.70m, 2.60m, Date(2018, 1, 1)),
        Skin("AK-47", "Vulcan", "rifles/ak-47", "Covert", 0.00m, 0.70m, 110.00m, Date(2013, 12, 1)),
        Skin("M4A4", "Neo-Noir", "rifles", "Covert", 0.00m, 0.70m, 22.00m, Date(2019, 3, 1)),
        Skin("USP-S", "Kill Confirmed", "pistols", "Covert", 0.00m, 0.70m, 48.00m, Date(2016, 4, 1)),
        Skin("Glock-18", "Fade", "pistols/glock-18", "Restricted", 0.00m, 0.08m, 400.00m, Date(2014, 8, 1)),
        Skin("Desert Eagle", "Blaze", "pistols", "Restricted", 0.00m, 0.08m, 380.00m, Date(2013, 8, 1)),
        Skin("AWP", "Dragon Lore", "rifles", "Covert", 0.00m, 0.70m, 2400.00m, Date(2014, 7, 1)),

        Knife("Kukri Knife", "Fade", 190.00m, Date(2025, 2, 6)),
        Knife("Karambit", "Doppler", 650.00m, Date(2014, 2, 20)),

        Simple("Sticker | Crown (Foil)", "Sticker", "stickers", 38.00m, SampleMarketplaceCoverage.SkinportOnly, Date(2013, 12, 1)),
        Simple("Sticker | Howling Dawn", "Sticker", "stickers", 120.00m, SampleMarketplaceCoverage.SkinportOnly, Date(2013, 12, 1)),
        Simple("Sticker | Flammable (Foil)", "Sticker", "stickers", 6.50m, SampleMarketplaceCoverage.SkinportOnly, Date(2014, 8, 1)),
        Simple("Sticker | Battle Scarred", "Sticker", "stickers", 0.45m, SampleMarketplaceCoverage.SkinportOnly, Date(2014, 8, 1)),
        Simple("Sticker | Bomb Code", "Sticker", "stickers", 0.12m, SampleMarketplaceCoverage.SkinportOnly, Date(2014, 8, 1)),

        Simple("Kilowatt Case", "Container", "containers", 0.90m, SampleMarketplaceCoverage.AllMarketplaces, Date(2025, 2, 6)),
        Simple("Operation Phoenix Weapon Case", "Container", "containers", 1.80m, SampleMarketplaceCoverage.AllMarketplaces, Date(2014, 2, 20)),
        Simple("Recoil Case", "Container", "containers", 0.55m, SampleMarketplaceCoverage.AllMarketplaces, Date(2022, 7, 1)),

        Simple("Kilowatt Case Key", "Key", "containers", 2.49m, SampleMarketplaceCoverage.AllMarketplaces, Date(2025, 2, 6)),
        Simple("Operation Phoenix Case Key", "Key", "containers", 2.49m, SampleMarketplaceCoverage.None, Date(2014, 2, 20)),

        Simple("Sir Bloody Miami Darryl | The Professionals", "Agent", "agents", 3.10m, SampleMarketplaceCoverage.AllMarketplaces, Date(2019, 11, 1)),
        Simple("Special Agent Ava | FBI", "Agent", "agents", 1.20m, SampleMarketplaceCoverage.AllMarketplaces, Date(2019, 11, 1)),

        Simple("Charm | Lil' Ava", "Charm", "charms", 4.50m, SampleMarketplaceCoverage.None, Date(2024, 6, 1)),
        Simple("Charm | Lil' Cap Gun", "Charm", "charms", 0.90m, SampleMarketplaceCoverage.None, Date(2024, 6, 1)),
    ];

    public static IReadOnlyList<SampleContainer> Containers { get; } =
    [
        new(
            "Kilowatt Case",
            "Kilowatt Case Key",
            [
                "Dual Berettas | Hideout",
                "SSG 08 | Dragonfire",
                "Glock-18 | Block-18",
                "M4A4 | Etch Lord",
                "AK-47 | Inheritance",
                "★ Kukri Knife | Fade",
            ],
            "the-kilowatt-collection"),
        new(
            "Operation Phoenix Weapon Case",
            "Operation Phoenix Case Key",
            [
                "MAC-10 | Heat",
                "Tec-9 | Sandstorm",
                "P90 | Trigon",
                "FAMAS | Sergeant",
                "AK-47 | Redline",
                "AWP | Asiimov",
                "★ Karambit | Doppler",
            ],
            "the-phoenix-collection"),

        // Sample simplification: a case that opens without a key, and the knife of the Phoenix case, so that every
        // container has an entry in each of the five tiers.
        new(
            "Recoil Case",
            null,
            [
                "Galil AR | Destroyer",
                "MP7 | Mischief",
                "P250 | Visions",
                "UMP-45 | Roadblock",
                "M4A1-S | Cyrex",
                "M4A1-S | Printstream",
                "★ Karambit | Doppler",
            ],
            null),
    ];

    public static IReadOnlyList<SampleCollection> Collections { get; } =
    [
        new("the-kilowatt-collection", "The Kilowatt Collection", "Kilowatt Case", Date(2025, 2, 6)),
        new("the-phoenix-collection", "The Phoenix Collection", "Operation Phoenix Weapon Case", Date(2014, 2, 20)),
    ];

    /// <summary>Identifiers 1 to 4, in this order.</summary>
    public static IReadOnlyList<SampleMarketplace> Marketplaces { get; } =
    [
        new(1, "Skinport", "Skinport", "https://skinport.com", MarketplaceType.PeerToPeer),
        new(2, "Waxpeer", "Waxpeer", "https://waxpeer.com", MarketplaceType.PeerToPeer),
        new(3, "BitSkins", "BitSkins", "https://bitskins.com", MarketplaceType.PeerToPeer),
        new(4, "SteamCommunityMarket", "Steam Community Market", "https://steamcommunity.com/market/", MarketplaceType.CommunityMarket),
    ];

    public static IReadOnlyList<SampleIndexDefinition> Indexes { get; } =
    [
        new(1, "VEI CS2 100", "CS2 100"),
        new(2, "VEI CS2 Case Index", "CS2 Case Index"),
    ];

    /// <summary>The variants of an item in page order: every exterior in the float range, normal then StatTrak, for a weapon skin; one <c>Standard</c> variant otherwise.</summary>
    public static IReadOnlyList<SampleVariant> GetVariants(SampleItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!item.HasExteriors)
        {
            var standard = new CounterStrike2VariantAttributes(null, false, false);
            return [new SampleVariant(standard.GetVariantLabel(), item.Name, standard, item.BasePrice, 0)];
        }

        var exteriors = ExteriorFloatBands.ExteriorsInRange(item.MinimumFloat!.Value, item.MaximumFloat!.Value);
        var variants = new List<SampleVariant>(exteriors.Count * 2);
        short sortOrder = 0;
        foreach (var isStatTrak in new[] { false, true })
        {
            foreach (var exterior in exteriors)
            {
                var attributes = new CounterStrike2VariantAttributes(exterior, isStatTrak, false);
                var prefix = isStatTrak ? "StatTrak™ " : string.Empty;
                var marketHashName = $"{prefix}{item.Name} ({ExteriorFloatBands.GetLabel(exterior)})";
                variants.Add(new SampleVariant(
                    attributes.GetVariantLabel(),
                    marketHashName,
                    attributes,
                    GetVariantBasePrice(item.BasePrice, attributes),
                    sortOrder++));
            }
        }

        return variants;
    }

    /// <summary>The United States dollar base price of a variant: the item's Field-Tested price times a factor for the exterior, times 2.5 for StatTrak.</summary>
    public static decimal GetVariantBasePrice(decimal itemBasePrice, CounterStrike2VariantAttributes attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        var exteriorFactor = attributes.Exterior switch
        {
            Exterior.FactoryNew => 2.2m,
            Exterior.MinimalWear => 1.35m,
            Exterior.FieldTested => 1.0m,
            Exterior.WellWorn => 0.85m,
            Exterior.BattleScarred => 0.75m,
            _ => 1.0m,
        };
        var statTrakFactor = attributes.IsStatTrak ? StatTrakPriceFactor : 1m;
        return Math.Round(itemBasePrice * exteriorFactor * statTrakFactor, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Stable key of an item at its (sample) source: the slug of its name, prefixed.</summary>
    public static string CreateSourceKey(string name) => "sample-" + SlugGenerator.Generate(name, "Item", 0).Value;

    private static SampleItem Skin(
        string weaponName,
        string finishName,
        string categoryPath,
        string rarityKey,
        decimal minimumFloat,
        decimal maximumFloat,
        decimal basePrice,
        DateOnly releasedOn)
    {
        var name = $"{weaponName} | {finishName}";
        return new SampleItem(
            CreateSourceKey(name),
            name,
            "WeaponSkin",
            categoryPath,
            rarityKey,
            weaponName,
            finishName,
            minimumFloat,
            maximumFloat,
            basePrice,
            SampleMarketplaceCoverage.AllMarketplaces,
            releasedOn);
    }

    private static SampleItem Knife(string weaponName, string finishName, decimal basePrice, DateOnly releasedOn)
    {
        var name = $"★ {weaponName} | {finishName}";
        return new SampleItem(
            CreateSourceKey(name),
            name,
            "Knife",
            "knives",
            "RareSpecialItem",
            weaponName,
            finishName,
            null,
            null,
            basePrice,
            SampleMarketplaceCoverage.AllMarketplaces,
            releasedOn);
    }

    private static SampleItem Simple(
        string name,
        string classKey,
        string categoryPath,
        decimal basePrice,
        SampleMarketplaceCoverage coverage,
        DateOnly releasedOn) =>
        new(CreateSourceKey(name), name, classKey, categoryPath, null, null, null, null, null, basePrice, coverage, releasedOn);

    private static DateOnly Date(int year, int month, int day) => new(year, month, day);
}
