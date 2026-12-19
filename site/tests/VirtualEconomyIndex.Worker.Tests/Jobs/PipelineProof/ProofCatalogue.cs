using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.PipelineProof;

/// <summary>
/// The catalogue of the pipeline proof: 5 skins with 12 variants, every variant with a market hash name. Every source key
/// starts with <c>proof-</c>.
/// </summary>
internal static class ProofCatalogue
{
    private const string RiflesCategoryKey = "csgo_inventory_weapon_category_rifles";
    private const string PistolsCategoryKey = "csgo_inventory_weapon_category_pistols";
    private const string RarityKey = "rarity_legendary_weapon";

    /// <summary>The market hash names of the 12 variants, in a fixed order the connectors use.</summary>
    public static IReadOnlyList<string> MarketHashNames { get; } = Snapshot().Variants.Select(variant => variant.MarketHashName!).ToList();

    public static CounterStrike2CatalogueSnapshot Snapshot()
    {
        CatalogueSkin[] skins =
        [
            Skin("proof-skin-1", "AK-47 | Proof Redline", "AK-47", RiflesCategoryKey, "Rifles"),
            Skin("proof-skin-2", "AWP | Proof Asiimov", "AWP", RiflesCategoryKey, "Rifles"),
            Skin("proof-skin-3", "M4A4 | Proof Howl", "M4A4", RiflesCategoryKey, "Rifles"),
            Skin("proof-skin-4", "Glock-18 | Proof Fade", "Glock-18", PistolsCategoryKey, "Pistols"),
            Skin("proof-skin-5", "Desert Eagle | Proof Blaze", "Desert Eagle", PistolsCategoryKey, "Pistols"),
        ];
        CatalogueVariant[] variants =
        [
            Variant("proof-skin-1", "AK-47 | Proof Redline (Factory New)", "Factory New"),
            Variant("proof-skin-1", "AK-47 | Proof Redline (Field-Tested)", "Field-Tested"),
            Variant("proof-skin-1", "StatTrak™ AK-47 | Proof Redline (Field-Tested)", "Field-Tested", isStatTrak: true),
            Variant("proof-skin-2", "AWP | Proof Asiimov (Field-Tested)", "Field-Tested"),
            Variant("proof-skin-2", "AWP | Proof Asiimov (Battle-Scarred)", "Battle-Scarred"),
            Variant("proof-skin-2", "StatTrak™ AWP | Proof Asiimov (Field-Tested)", "Field-Tested", isStatTrak: true),
            Variant("proof-skin-3", "M4A4 | Proof Howl (Factory New)", "Factory New"),
            Variant("proof-skin-3", "M4A4 | Proof Howl (Minimal Wear)", "Minimal Wear"),
            Variant("proof-skin-4", "Glock-18 | Proof Fade (Factory New)", "Factory New"),
            Variant("proof-skin-4", "Glock-18 | Proof Fade (Minimal Wear)", "Minimal Wear"),
            Variant("proof-skin-5", "Desert Eagle | Proof Blaze (Factory New)", "Factory New"),
            Variant("proof-skin-5", "Desert Eagle | Proof Blaze (Minimal Wear)", "Minimal Wear"),
        ];

        return new CounterStrike2CatalogueSnapshot(
            skins,
            variants,
            [],
            [],
            [],
            "proof-hash",
            new DateTime(2027, 1, 1, 11, 0, 0, DateTimeKind.Utc),
            false);
    }

    private static CatalogueSkin Skin(string sourceKey, string name, string weaponName, string categoryKey, string categoryName) =>
        new(sourceKey, name, "proof-weapon-" + weaponName, weaponName, categoryKey, categoryName, "Finish", RarityKey, "Classified",
            0.00m, 0.70m, true, false, null, [], []);

    private static CatalogueVariant Variant(string skinSourceKey, string marketHashName, string exteriorName, bool isStatTrak = false) =>
        new(skinSourceKey + "-" + marketHashName, skinSourceKey, marketHashName, marketHashName, exteriorName, isStatTrak, false, false, null, null, null, null);
}

/// <summary>Returns the proof catalogue; it never touches the network.</summary>
internal sealed class ProofCatalogueSource : ICounterStrike2CatalogueSource
{
    public int CallCount { get; private set; }

    public Task<CounterStrike2CatalogueSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        CallCount++;
        return Task.FromResult(ProofCatalogue.Snapshot());
    }
}
