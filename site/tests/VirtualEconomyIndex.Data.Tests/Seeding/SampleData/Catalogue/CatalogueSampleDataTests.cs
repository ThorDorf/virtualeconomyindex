using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

[Trait("Category", "Integration")]
public sealed class CatalogueSampleDataTests : IClassFixture<SeededSampleDatabase>
{
    private readonly SeededSampleDatabase database;

    public CatalogueSampleDataTests(SeededSampleDatabase database)
    {
        this.database = database;
    }

    // The Oracle provider cannot read DATE columns into DateOnly (InvalidCastException), so tests project the columns they need.

    [Fact]
    public async Task The_catalogue_has_the_quantities_of_the_data_model()
    {
        await using var context = database.CreateContext();

        Assert.Equal(1, await context.Set<Game>().CountAsync(game => game.Slug == "cs2"));
        Assert.Equal(10, await context.Set<ItemCategory>().CountAsync());
        Assert.Equal(5, await context.Set<Rarity>().CountAsync());
        Assert.Equal(40, await context.Set<Item>().CountAsync());
        Assert.Equal(2, await context.Set<Collection>().CountAsync());
        Assert.Equal(3, await context.Set<Container>().CountAsync());

        var variantCount = await context.Set<ItemVariant>().CountAsync();
        Assert.InRange(variantCount, 190, 210);

        var itemsByClass = await context.Set<Item>()
            .GroupBy(item => item.ItemClassIdentifier)
            .Select(group => new { Class = group.Key, Count = group.Count() })
            .ToListAsync();
        var classKeys = await context.Set<ItemClass>().ToDictionaryAsync(itemClass => itemClass.Identifier, itemClass => itemClass.ClassKey);
        var countsByClassKey = itemsByClass.ToDictionary(entry => classKeys[entry.Class], entry => entry.Count);
        Assert.Equal(
            new Dictionary<string, int>
            {
                ["WeaponSkin"] = 24,
                ["Knife"] = 2,
                ["Sticker"] = 5,
                ["Container"] = 3,
                ["Key"] = 2,
                ["Agent"] = 2,
                ["Charm"] = 2,
            }.OrderBy(pair => pair.Key),
            countsByClassKey.OrderBy(pair => pair.Key));
    }

    [Fact]
    public async Task The_categories_include_rifles_and_ak_47_below_it()
    {
        await using var context = database.CreateContext();

        var paths = await context.Set<ItemCategory>().Select(category => category.Path).ToListAsync();
        var rifles = await context.Set<ItemCategory>().SingleAsync(category => category.Path == "rifles");
        var akForty = await context.Set<ItemCategory>().SingleAsync(category => category.Path == "rifles/ak-47");

        Assert.Contains("rifles", paths);
        Assert.Contains("rifles/ak-47", paths);
        Assert.Equal(rifles.Identifier, akForty.ParentCategoryIdentifier);
        Assert.All(paths, path => Assert.True(path.Split('/').Length <= 2));
    }

    [Fact]
    public async Task The_well_known_item_slugs_resolve()
    {
        await using var context = database.CreateContext();

        var slugs = await context.Set<Item>().Select(item => item.Slug).ToListAsync();

        foreach (var slug in new[]
        {
            "ak-47-redline", "kilowatt-case", "kilowatt-case-key", "operation-phoenix-weapon-case",
            "sticker-crown-foil", "charm-lil-ava",
        })
        {
            Assert.Contains(slug, slugs);
        }

        var collectionSlugs = await context.Set<Collection>().Select(collection => collection.Slug).ToListAsync();
        Assert.Equal(["the-kilowatt-collection", "the-phoenix-collection"], collectionSlugs.Order().ToList());
    }

    [Fact]
    public async Task Every_slug_is_registered_as_current_in_the_slug_registry()
    {
        await using var context = database.CreateContext();

        var itemCount = await context.Set<Item>().CountAsync();
        var variantCount = await context.Set<ItemVariant>().CountAsync();
        var current = await context.Set<SlugRecord>().Where(record => record.IsCurrent).ToListAsync();

        Assert.Equal(itemCount, current.Count(record => record.EntityType == "Item"));
        Assert.Equal(variantCount, current.Count(record => record.EntityType == "ItemVariant"));
        Assert.Equal(10, current.Count(record => record.EntityType == "ItemCategory"));
        Assert.Equal(2, current.Count(record => record.EntityType == "Collection"));
        Assert.Equal(4, current.Count(record => record.EntityType == "Marketplace"));
        Assert.Equal(2, current.Count(record => record.EntityType == "Index"));
        Assert.Contains(current, record => record.ScopeKey == "global:index" && record.Slug == "cs2-100");
        Assert.Contains(current, record => record.ScopeKey == "global:index" && record.Slug == "cs2-case-index");
        Assert.Contains(current, record => record.ScopeKey == "global:marketplace" && record.Slug == "steam-community-market");
    }

    [Fact]
    public async Task Every_item_has_a_default_variant_of_its_own()
    {
        await using var context = database.CreateContext();

        var items = await context.Set<Item>()
            .Select(item => new { item.Identifier, item.DefaultVariantIdentifier })
            .ToListAsync();
        var variants = await context.Set<ItemVariant>()
            .Select(variant => new { variant.Identifier, variant.ItemIdentifier })
            .ToListAsync();

        Assert.All(items, item =>
        {
            Assert.NotNull(item.DefaultVariantIdentifier);
            var variant = variants.Single(candidate => candidate.Identifier == item.DefaultVariantIdentifier);
            Assert.Equal(item.Identifier, variant.ItemIdentifier);
        });
    }

    [Fact]
    public async Task Ak_47_redline_has_eight_variants_and_field_tested_is_the_default()
    {
        await using var context = database.CreateContext();

        var item = await context.Set<Item>()
            .Where(candidate => candidate.Slug == "ak-47-redline")
            .Select(candidate => new { candidate.Identifier, candidate.GameIdentifier, candidate.DefaultVariantIdentifier, candidate.AttributesJson })
            .SingleAsync();
        var variants = await context.Set<ItemVariant>().Where(variant => variant.ItemIdentifier == item.Identifier).ToListAsync();
        var defaultVariant = variants.Single(variant => variant.Identifier == item.DefaultVariantIdentifier);
        var attributes = GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(item.AttributesJson)!;

        Assert.Equal(8, variants.Count);
        Assert.Equal("field-tested", defaultVariant.Slug);
        Assert.Equal("AK-47 | Redline (Field-Tested)", defaultVariant.MarketHashName);
        Assert.Contains(variants, variant => variant.MarketHashName == "StatTrak™ AK-47 | Redline (Field-Tested)");
        Assert.Contains(variants, variant => variant.Slug == "stattrak-field-tested");
        Assert.Equal(0.10m, attributes.MinimumFloat);
        Assert.Equal(0.70m, attributes.MaximumFloat);
        Assert.All(variants, variant => Assert.Equal(item.GameIdentifier, variant.GameIdentifier));
    }

    [Fact]
    public async Task Items_without_exteriors_have_one_standard_variant()
    {
        await using var context = database.CreateContext();

        var itemIdentifier = await context.Set<Item>()
            .Where(candidate => candidate.Slug == "sticker-crown-foil")
            .Select(candidate => candidate.Identifier)
            .SingleAsync();
        var variant = await context.Set<ItemVariant>().SingleAsync(candidate => candidate.ItemIdentifier == itemIdentifier);

        Assert.Equal("standard", variant.Slug);
        Assert.Equal("Sticker | Crown (Foil)", variant.MarketHashName);
    }

    [Fact]
    public async Task The_kilowatt_case_has_its_key_and_a_collection_with_exactly_its_contents()
    {
        await using var context = database.CreateContext();

        var caseIdentifier = await ItemIdentifierAsync(context, "kilowatt-case");
        var keyIdentifier = await ItemIdentifierAsync(context, "kilowatt-case-key");
        var container = await context.Set<Container>().SingleAsync(candidate => candidate.ItemIdentifier == caseIdentifier);
        var collectionIdentifier = await context.Set<Collection>()
            .Where(candidate => candidate.Slug == "the-kilowatt-collection")
            .Select(candidate => candidate.Identifier)
            .SingleAsync();
        var contents = await context.Set<ContainerContent>()
            .Where(content => content.ContainerIdentifier == container.Identifier)
            .Select(content => content.ItemIdentifier)
            .ToListAsync();
        var collectionItems = await context.Set<CollectionItem>()
            .Where(item => item.CollectionIdentifier == collectionIdentifier)
            .Select(item => item.ItemIdentifier)
            .ToListAsync();

        Assert.Equal(keyIdentifier, container.KeyItemIdentifier);
        Assert.Equal(ContainerType.Case, container.ContainerType);
        Assert.NotEmpty(contents);
        Assert.Equal(contents.Order().ToList(), collectionItems.Order().ToList());
    }

    [Fact]
    public async Task Ak_47_redline_is_classified_in_the_phoenix_case_and_the_phoenix_collection()
    {
        await using var context = database.CreateContext();

        var redline = await context.Set<Item>()
            .Where(item => item.Slug == "ak-47-redline")
            .Select(item => new { item.Identifier, item.RarityIdentifier })
            .SingleAsync();
        var phoenixCaseIdentifier = await ItemIdentifierAsync(context, "operation-phoenix-weapon-case");
        var container = await context.Set<Container>().SingleAsync(candidate => candidate.ItemIdentifier == phoenixCaseIdentifier);
        var collectionIdentifier = await context.Set<Collection>()
            .Where(candidate => candidate.Slug == "the-phoenix-collection")
            .Select(candidate => candidate.Identifier)
            .SingleAsync();
        var classified = await context.Set<Rarity>().SingleAsync(rarity => rarity.RarityKey == "Classified");

        var content = await context.Set<ContainerContent>().SingleAsync(
            candidate => candidate.ContainerIdentifier == container.Identifier && candidate.ItemIdentifier == redline.Identifier);

        Assert.Equal(classified.Identifier, content.RarityIdentifier);
        Assert.Equal(classified.Identifier, redline.RarityIdentifier);
        Assert.True(await context.Set<CollectionItem>().AnyAsync(
            item => item.CollectionIdentifier == collectionIdentifier && item.ItemIdentifier == redline.Identifier));
    }

    [Fact]
    public async Task Every_container_has_the_five_tier_odds_and_an_entry_in_every_tier()
    {
        await using var context = database.CreateContext();

        var rarities = await context.Set<Rarity>().ToDictionaryAsync(rarity => rarity.Identifier, rarity => rarity.RarityKey);
        var containers = await context.Set<Container>().ToListAsync();

        foreach (var container in containers)
        {
            var odds = await context.Set<ContainerRarityOdds>()
                .Where(candidate => candidate.ContainerIdentifier == container.Identifier)
                .ToListAsync();
            var contentRarities = await context.Set<ContainerContent>()
                .Where(content => content.ContainerIdentifier == container.Identifier)
                .Select(content => content.RarityIdentifier)
                .Distinct()
                .ToListAsync();

            Assert.Equal(1.0000m, odds.Sum(entry => entry.Probability));
            Assert.Equal(0.7992m, odds.Single(entry => rarities[entry.RarityIdentifier] == "MilSpec").Probability);
            Assert.Equal(0.0026m, odds.Single(entry => rarities[entry.RarityIdentifier] == "RareSpecialItem").Probability);
            Assert.Equal(5, contentRarities.Count);
        }
    }

    [Fact]
    public async Task The_four_marketplaces_have_identifiers_one_to_four_and_are_enabled_and_displayed()
    {
        await using var context = database.CreateContext();

        var marketplaces = await context.Set<Marketplace>().OrderBy(marketplace => marketplace.Identifier).ToListAsync();

        Assert.Equal(["Skinport", "Waxpeer", "BitSkins", "SteamCommunityMarket"], marketplaces.Select(marketplace => marketplace.ConnectorName));
        Assert.Equal(["skinport", "waxpeer", "bitskins", "steam-community-market"], marketplaces.Select(marketplace => marketplace.Slug));
        Assert.Equal([1, 2, 3, 4], marketplaces.Select(marketplace => (int)marketplace.Identifier));
        Assert.All(marketplaces, marketplace =>
        {
            Assert.True(marketplace.IsEnabled);
            Assert.True(marketplace.IsDisplayed);
            Assert.True(marketplace.IncludesInReferencePrice);
        });
    }

    [Fact]
    public async Task The_two_indexes_are_live_with_base_value_1000_and_a_base_date_120_days_back()
    {
        await using var context = database.CreateContext();

        var indexes = await context.Set<MarketIndex>()
            .OrderBy(index => index.Identifier)
            .Select(index => new { index.Slug, index.Name, index.Status, index.BaseValue })
            .ToListAsync();
        var baseDates = await context.Database
            .SqlQuery<string>($"SELECT CAST(base_date AS CHAR) AS Value FROM indexes ORDER BY identifier")
            .ToListAsync();

        Assert.Equal(["cs2-100", "cs2-case-index"], indexes.Select(index => index.Slug));
        Assert.Equal(["VEI CS2 100", "VEI CS2 Case Index"], indexes.Select(index => index.Name));
        Assert.All(indexes, index =>
        {
            Assert.Equal(IndexStatus.Live, index.Status);
            Assert.Equal(1000m, index.BaseValue);
        });
        Assert.Equal(["2026-09-03", "2026-09-03"], baseDates);
    }

    private static Task<int> ItemIdentifierAsync(VirtualEconomyIndexDbContext context, string slug) =>
        context.Set<Item>().Where(item => item.Slug == slug).Select(item => item.Identifier).SingleAsync();
}
