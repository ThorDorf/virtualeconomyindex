using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.CatalogueImportJob;

public sealed class CatalogueImportPlanBuilderTests
{
    private static readonly Dictionary<string, string> PluralNames = new(StringComparer.Ordinal)
    {
        ["Sticker"] = "Stickers",
        ["Agent"] = "Agents",
        ["Items"] = "Items",
    };

    [Fact]
    public void SkinsGetTheirClassByCategory()
    {
        var plan = Build(TestCatalogue.Standard());

        Assert.Equal("WeaponSkin", Item(plan, "test-skin-redline").ItemClassKey);
        Assert.Equal("Knife", Item(plan, "test-skin-karambit").ItemClassKey);
        Assert.Equal("Gloves", Item(plan, "test-skin-gloves").ItemClassKey);
        Assert.Equal("Container", Item(plan, "test-crate").ItemClassKey);
    }

    [Fact]
    public void CategoriesAreTheWeaponCategoryAndOnePerWeaponAndOnePerSimpleClass()
    {
        var plan = Build(TestCatalogue.Standard());

        Assert.Equal(
            ["rifles", "rifles/ak-47", "knives", "knives/karambit", "gloves", "gloves/sport-gloves", "stickers", "agents"],
            plan.Categories.Select(category => category.Path));
        Assert.Equal("rifles/ak-47", Item(plan, "test-skin-redline").CategoryPath);
        Assert.Equal("stickers", Item(plan, "test-sticker-a").CategoryPath);
        Assert.Null(Item(plan, "test-crate").CategoryPath);
        Assert.Equal("rifles", plan.Categories.Single(category => category.Path == "rifles/ak-47").ParentPath);
    }

    [Fact]
    public void AReservedTopLevelSlugIsAnError()
    {
        var snapshot = TestCatalogue.Snapshot([TestCatalogue.Skin("test-skin-x", "X | Y", "X", "test-category", "Items")], [], []);

        Assert.Throws<CatalogueImportException>(() => Build(snapshot));
    }

    [Fact]
    public void VariantsAreOrderedNormalStatTrakSouvenirEachFromFactoryNewToBattleScarred()
    {
        var plan = Build(TestCatalogue.Standard());

        var variants = Item(plan, "test-skin-redline").Variants;
        Assert.Equal(["factory-new", "field-tested", "stattrak-field-tested", "souvenir-minimal-wear"], variants.Select(variant => variant.Slug));
        Assert.Equal(["Factory New", "Field-Tested", "StatTrak Field-Tested", "Souvenir Minimal Wear"], variants.Select(variant => variant.Label));
        Assert.Equal([0, 2, 7, 11], variants.Select(variant => (int)variant.SortOrder));
    }

    [Fact]
    public void AnItemWithOneVariantGetsTheSlugStandard()
    {
        var plan = Build(TestCatalogue.Standard());

        Assert.Equal("standard", Assert.Single(Item(plan, "test-skin-gloves").Variants).Slug);
        var agentVariant = Assert.Single(Item(plan, "test-agent").Variants);
        Assert.Equal("standard", agentVariant.Slug);
        Assert.Null(agentVariant.MarketHashName);
    }

    [Fact]
    public void ARepeatedMarketHashNameIsDropped()
    {
        var snapshot = TestCatalogue.Snapshot(
            [],
            [],
            [TestCatalogue.Simple("Sticker", "test-sticker-a", "A", "Same"), TestCatalogue.Simple("Sticker", "test-sticker-b", "B", "Same")]);

        var plan = Build(snapshot);

        Assert.Equal(1, plan.DroppedVariantCount);
        Assert.Empty(Item(plan, "test-sticker-b").Variants);
    }

    [Fact]
    public void ItemsAreOrderedBySourceKeyAndRecordsWithoutNameAreSkipped()
    {
        var snapshot = TestCatalogue.Snapshot(
            [],
            [],
            [TestCatalogue.Simple("Sticker", "test-b", "B", "B"), TestCatalogue.Simple("Sticker", "test-a", "A", "A"), TestCatalogue.Simple("Sticker", "test-c", " ", "C")]);

        var plan = Build(snapshot);

        Assert.Equal(["test-a", "test-b"], plan.Items.Select(item => item.SourceKey));
        Assert.Equal(1, plan.SkippedRecordCount);
    }

    [Fact]
    public void AContainerGetsItsFirstSaleDate()
    {
        var plan = Build(TestCatalogue.Standard());

        Assert.Equal(new DateOnly(2020, 1, 15), Item(plan, "test-crate").ReleasedOn);
        Assert.Null(CatalogueImportPlanBuilder.ParseReleaseDate("not a date"));
    }

    [Fact]
    public void RaritiesAreListedOnceInOrderOfFirstUse()
    {
        var plan = Build(TestCatalogue.Standard());

        Assert.Equal(["rarity_legendary_weapon", "rarity_rare", "rarity_common"], plan.Rarities.Select(rarity => rarity.RarityKey));
        Assert.Equal("Classified", plan.Rarities[0].Name);
        Assert.Equal("rarity_common", plan.Rarities[2].Name);
    }

    [Fact]
    public void MakeUniqueAddsTwoThenThree()
    {
        var used = new HashSet<string>(StringComparer.Ordinal);

        Assert.Equal("a", CatalogueImportPlanBuilder.MakeUnique("a", used));
        Assert.Equal("a-2", CatalogueImportPlanBuilder.MakeUnique("a", used));
        Assert.Equal("a-3", CatalogueImportPlanBuilder.MakeUnique("a", used));
    }

    [Fact]
    public void ASimpleClassWithoutAnItemClassRowIsAnError()
    {
        var snapshot = TestCatalogue.Snapshot([], [], [TestCatalogue.Simple("Patch", "test-patch", "Patch | X", "Patch | X")]);

        Assert.Throws<CatalogueImportException>(() => Build(snapshot));
    }

    private static CatalogueImportPlan Build(VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2.CounterStrike2CatalogueSnapshot snapshot) =>
        CatalogueImportPlanBuilder.Build(snapshot, TestCatalogue.KnivesKey, TestCatalogue.GlovesKey, PluralNames);

    private static PlannedItem Item(CatalogueImportPlan plan, string sourceKey) =>
        plan.Items.Single(item => item.SourceKey == sourceKey);
}
