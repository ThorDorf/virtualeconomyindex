using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.CatalogueImportJob;

/// <summary>Builds catalogue snapshots for the tests; every source key starts with <c>test-</c>.</summary>
internal static class TestCatalogue
{
    public const string RiflesKey = "csgo_inventory_weapon_category_rifles";
    public const string KnivesKey = "sfui_invpanel_filter_melee";
    public const string GlovesKey = "sfui_invpanel_filter_gloves";

    public static CatalogueSkin Skin(string sourceKey, string name, string weaponName, string categoryKey = RiflesKey, string categoryName = "Rifles") =>
        new(sourceKey, name, "test-weapon-" + weaponName, weaponName, categoryKey, categoryName, "Finish", "rarity_legendary_weapon", "Classified",
            0.00m, 0.70m, true, false, "https://images.example.test/" + sourceKey + ".png", [], []);

    public static CatalogueVariant Variant(string skinSourceKey, string? marketHashName, string? exteriorName, bool isStatTrak = false, bool isSouvenir = false) =>
        new(skinSourceKey + "-" + (marketHashName ?? exteriorName ?? "none"), skinSourceKey, marketHashName ?? "unnamed", marketHashName, exteriorName,
            isStatTrak, isSouvenir, false, null, null, null, null);

    public static CatalogueSimpleItem Simple(string classKey, string sourceKey, string name, string? marketHashName) =>
        new(classKey, sourceKey, name, marketHashName, "rarity_rare", "High Grade", null, [], []);

    public static CatalogueContainer Crate(string sourceKey, string name, string firstSaleDate) =>
        new(sourceKey, name, "Case", CatalogueContainerType.Case, name, null, "rarity_common", firstSaleDate, null, []);

    public static CounterStrike2CatalogueSnapshot Snapshot(
        IEnumerable<CatalogueSkin> skins,
        IEnumerable<CatalogueVariant> variants,
        IEnumerable<CatalogueSimpleItem> simpleItems,
        IEnumerable<CatalogueContainer>? containers = null,
        string contentHash = "test-hash") =>
        new([.. skins], [.. variants], [.. containers ?? []], [], [.. simpleItems], contentHash, new DateTime(2027, 1, 1, 11, 0, 0, DateTimeKind.Utc), false);

    /// <summary>
    /// The standard test catalogue: an AK-47 with four variants, a knife, gloves, two stickers with the same name, an
    /// agent whose only variant has no market hash name, and a case.
    /// </summary>
    public static CounterStrike2CatalogueSnapshot Standard(string redlineName = "AK-47 | Redline", bool withSecondSticker = true, string contentHash = "test-hash")
    {
        CatalogueSkin[] skins =
        [
            Skin("test-skin-redline", redlineName, "AK-47"),
            Skin("test-skin-karambit", "★ Karambit | Fade", "Karambit", KnivesKey, "Knives"),
            Skin("test-skin-gloves", "★ Sport Gloves | Vice", "Sport Gloves", GlovesKey, "Gloves"),
        ];
        CatalogueVariant[] variants =
        [
            Variant("test-skin-redline", "AK-47 | Redline (Factory New)", "Factory New"),
            Variant("test-skin-redline", "AK-47 | Redline (Field-Tested)", "Field-Tested"),
            Variant("test-skin-redline", "StatTrak™ AK-47 | Redline (Field-Tested)", "Field-Tested", isStatTrak: true),
            Variant("test-skin-redline", "Souvenir AK-47 | Redline (Minimal Wear)", "Minimal Wear", isSouvenir: true),
            Variant("test-skin-karambit", "★ Karambit | Fade (Factory New)", "Factory New"),
            Variant("test-skin-karambit", "★ StatTrak™ Karambit | Fade (Factory New)", "Factory New", isStatTrak: true),
            Variant("test-skin-gloves", "★ Sport Gloves | Vice (Minimal Wear)", "Minimal Wear"),
        ];
        var simpleItems = new List<CatalogueSimpleItem>
        {
            Simple("Sticker", "test-sticker-a", "Sticker | Test Team", "Sticker | Test Team"),
            Simple("Agent", "test-agent", "Test Agent | Test Unit", null),
        };
        if (withSecondSticker)
        {
            simpleItems.Add(Simple("Sticker", "test-sticker-b", "Sticker | Test Team", "Sticker | Test Team (Holo)"));
        }

        return Snapshot(skins, variants, simpleItems, [Crate("test-crate", "Test Case", "2020/01/15")], contentHash);
    }

    /// <summary>A snapshot of <paramref name="count"/> rifle skins with one variant each.</summary>
    public static CounterStrike2CatalogueSnapshot ManySkins(int count, string contentHash)
    {
        var skins = Enumerable.Range(1, count)
            .Select(number => Skin($"test-skin-{number:D4}", $"Test Rifle | Finish {number:D4}", "Test Rifle"))
            .ToList();
        var variants = skins.Select(skin => Variant(skin.SourceKey, skin.Name + " (Field-Tested)", "Field-Tested")).ToList();
        return Snapshot(skins, variants, [], null, contentHash);
    }
}

/// <summary>Returns the snapshot a test sets and counts the calls.</summary>
internal sealed class FakeCatalogueSource : ICounterStrike2CatalogueSource
{
    public FakeCatalogueSource(CounterStrike2CatalogueSnapshot snapshot)
    {
        Snapshot = snapshot;
    }

    public CounterStrike2CatalogueSnapshot Snapshot { get; set; }

    public int CallCount { get; private set; }

    public Task<CounterStrike2CatalogueSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        CallCount++;
        return Task.FromResult(Snapshot);
    }
}
