using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Worker.Tests.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.CatalogueImportJobContainers;

/// <summary>Builds catalogue snapshots with containers and collections for the tests; every source key starts with <c>test-</c>.</summary>
internal static class ContainerTestCatalogue
{
    /// <summary>The source gives a knife the rarity of Covert.</summary>
    public const string KnifeRarityKey = "rarity_ancient_weapon";

    private static readonly string[] SkinRarityKeys =
        ["rarity_rare_weapon", "rarity_mythical_weapon", "rarity_legendary_weapon", "rarity_ancient_weapon"];

    private static CatalogueContainerContent Content(string sourceKey, string name, string rarityKey, bool isSpecial = false) =>
        new(sourceKey, name, rarityKey, rarityKey, isSpecial);

    /// <summary>
    /// Four rifle skins (one per tier), a knife with the rarity of Covert, a sticker, a key, the case "Test Case One" with all
    /// of them (and the key), a sticker capsule and a collection of the first three skins. The options add a second case,
    /// a second collection or take the knife out of the first case.
    /// </summary>
    public static CounterStrike2CatalogueSnapshot Build(
        string contentHash,
        bool withSecondCase = false,
        bool withSecondCollection = false,
        bool withoutKnifeInFirstCase = false)
    {
        var skins = SkinRarityKeys
            .Select((rarityKey, index) => TestCatalogue.Skin($"test-skin-{index}", $"Test Rifle | Finish {index}", "Test Rifle") with { RarityKey = rarityKey })
            .Append(TestCatalogue.Skin("test-skin-knife", "★ Test Knife | Fade", "Test Knife", TestCatalogue.KnivesKey, "Knives") with { RarityKey = KnifeRarityKey, HasStatTrak = true })
            .ToList();
        var variants = skins.Select(skin => TestCatalogue.Variant(skin.SourceKey, skin.Name + " (Field-Tested)", "Field-Tested")).ToList();
        var simpleItems = new List<CatalogueSimpleItem>
        {
            TestCatalogue.Simple(CatalogueItemClassKeys.Key, "test-key", "Test Case Key", "Test Case Key"),
            TestCatalogue.Simple(CatalogueItemClassKeys.Sticker, "test-sticker", "Sticker | Test Team", "Sticker | Test Team"),
        };

        var firstCaseContents = skins
            .Where(skin => skin.SourceKey != "test-skin-knife")
            .Select(skin => Content(skin.SourceKey, skin.Name, skin.RarityKey!))
            .ToList();
        if (!withoutKnifeInFirstCase)
        {
            firstCaseContents.Add(Content("test-skin-knife", "★ Test Knife | Fade", KnifeRarityKey, isSpecial: true));
        }

        var containers = new List<CatalogueContainer>
        {
            new("test-crate-1", "Test Case One", "Case", CatalogueContainerType.Case, "Test Case One", "test-key", "rarity_common", "2020/01/15", null, firstCaseContents),
            new("test-capsule", "Test Sticker Capsule", "Sticker Capsule", CatalogueContainerType.Capsule, "Test Sticker Capsule", null, "rarity_common", "2021/02/01", null,
                [Content("test-sticker", "Sticker | Test Team", "rarity_rare", false)]),
        };
        if (withSecondCase)
        {
            containers.Add(new("test-crate-2", "Test Case Two", "Case", CatalogueContainerType.Case, "Test Case Two", null, "rarity_common", "2027/01/01", null,
                [Content("test-skin-0", skins[0].Name, skins[0].RarityKey!), Content("test-skin-3", skins[3].Name, skins[3].RarityKey!)]));
        }

        var collections = new List<CatalogueCollection>
        {
            new("test-collection-1", "Test Collection", "2020/01/15", null, ["test-skin-0", "test-skin-1", "test-skin-2"], ["test-crate-1"]),
        };
        if (withSecondCollection)
        {
            collections.Add(new("test-collection-2", "Test Collection", "2027/01/01", null, ["test-skin-3"], []));
        }

        var snapshot = TestCatalogue.Snapshot(skins, variants, simpleItems, containers, contentHash);
        return snapshot with { Collections = collections };
    }

    /// <summary>The first skin a second time under the same names, as the source lists two models of one skin; the case and the collection name the second.</summary>
    public static CounterStrike2CatalogueSnapshot WithTwinOfTheFirstSkin(string contentHash)
    {
        const string twinKey = "test-skin-twin";
        var snapshot = Build(contentHash);
        var first = snapshot.Skins.Single(skin => skin.SourceKey == "test-skin-0");
        return snapshot with
        {
            Skins = [.. snapshot.Skins, first with { SourceKey = twinKey }],
            Variants = [.. snapshot.Variants, TestCatalogue.Variant(twinKey, first.Name + " (Field-Tested)", "Field-Tested")],
            Containers =
            [
                .. snapshot.Containers.Select(container => container with
                {
                    Contents = [.. container.Contents.Select(content => content.ItemSourceKey == "test-skin-0" ? content with { ItemSourceKey = twinKey } : content)],
                }),
            ],
            Collections = [.. snapshot.Collections.Select(collection => collection with { ItemSourceKeys = [.. collection.ItemSourceKeys.Select(key => key == "test-skin-0" ? twinKey : key)] })],
        };
    }
}
