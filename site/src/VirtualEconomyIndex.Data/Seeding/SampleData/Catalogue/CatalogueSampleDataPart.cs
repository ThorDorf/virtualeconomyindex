using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// Inserts the sample catalogue (<see cref="SampleCatalogue"/>): rarities, categories, items, variants, containers,
/// collections, marketplaces, indexes and the <c>slugs</c> of all of them. Identifiers are assigned here, in list
/// order, so two databases seeded alike hold identical rows. All rows are written in one transaction.
/// </summary>
internal sealed class CatalogueSampleDataPart : ISampleDataPart
{
    private static readonly string[] PictureColours = ["red", "orange", "green", "teal", "blue", "violet"];

    public const int PartOrder = 100;

    private const string ItemEntityType = "Item";
    private const string VariantEntityType = "ItemVariant";
    private const string CategoryEntityType = "ItemCategory";
    private const string CollectionEntityType = "Collection";
    private const string MarketplaceEntityType = "Marketplace";
    private const string IndexEntityType = "Index";

    private readonly ISlugAllocator slugAllocator;

    public CatalogueSampleDataPart(ISlugAllocator slugAllocator)
    {
        this.slugAllocator = slugAllocator;
    }

    public int Order => PartOrder;

    public async Task SeedAsync(SampleDataContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var database = context.Context;
        var now = context.NowUtc;

        var game = await database.Set<Game>().SingleAsync(candidate => candidate.Slug == SampleCatalogue.GameSlug, cancellationToken);
        var itemClasses = await database.Set<ItemClass>()
            .Where(itemClass => itemClass.GameIdentifier == game.Identifier)
            .ToDictionaryAsync(itemClass => itemClass.ClassKey, StringComparer.Ordinal, cancellationToken);
        var dollar = await database.Set<Currency>()
            .SingleAsync(currency => currency.Code == SampleCatalogue.UnitedStatesDollarCode, cancellationToken);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Slugs first: the allocator saves the context on every call, so no entity may be pending yet.
        var categoryPlan = await PlanCategoriesAsync(game, now, itemClasses, cancellationToken);
        var itemPlan = await PlanItemsAsync(game, cancellationToken);
        var collectionPlan = await PlanCollectionsAsync(game, cancellationToken);
        var marketplaceSlugs = await AllocateMarketplaceSlugsAsync(cancellationToken);
        var indexSlugs = await AllocateIndexSlugsAsync(cancellationToken);

        var rarityIdentifiers = SampleCatalogue.Rarities
            .Select((rarity, index) => (rarity.RarityKey, Identifier: (short)(index + 1)))
            .ToDictionary(pair => pair.RarityKey, pair => pair.Identifier, StringComparer.Ordinal);
        var items = CreateItems(game, now, itemClasses, categoryPlan, rarityIdentifiers, itemPlan);
        await AllocateVariantSlugsAsync(items, cancellationToken);

        database.Set<Rarity>().AddRange(CreateRarities(game, now));
        database.Set<ItemCategory>().AddRange(categoryPlan.Categories);
        await database.SaveChangesAsync(cancellationToken);

        database.Set<Item>().AddRange(items.Select(entry => entry.Item));
        await database.SaveChangesAsync(cancellationToken);

        database.Set<ItemVariant>().AddRange(items.SelectMany(entry => entry.Variants));
        await database.SaveChangesAsync(cancellationToken);

        foreach (var entry in items)
        {
            entry.Item.DefaultVariantIdentifier = SelectDefaultVariant(entry.Variants);
        }

        await database.SaveChangesAsync(cancellationToken);

        var itemsByName = items.ToDictionary(entry => entry.Item.Name, entry => entry.Item, StringComparer.Ordinal);
        AddContainers(database, now, itemsByName, rarityIdentifiers);
        AddCollections(database, game, now, itemsByName, collectionPlan);
        AddMarketplaces(database, now, dollar, marketplaceSlugs);
        AddIndexes(database, game, now, indexSlugs);
        UpdateCategoryItemCounts(categoryPlan.Categories, items);
        await database.SaveChangesAsync(cancellationToken);

        // The allocator stamps slugs with the clock of the host; anchor them at the sample time like every other row.
        await database.Database.ExecuteSqlInterpolatedAsync($"UPDATE slugs SET created_at_utc = {now}", cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static SampleItem FindSampleItem(Item item) =>
        SampleCatalogue.Items.Single(sample => string.Equals(sample.SourceKey, item.SourceKey, StringComparison.Ordinal));

    private static List<Rarity> CreateRarities(Game game, DateTime now) =>
        SampleCatalogue.Rarities
            .Select((rarity, index) => new Rarity
            {
                Identifier = (short)(index + 1),
                CreatedAtUtc = now,
                GameIdentifier = game.Identifier,
                RarityKey = rarity.RarityKey,
                Name = rarity.Name,
                ColourHex = rarity.ColourHex,
                SortOrder = (short)(index + 1),
            })
            .ToList();

    private async Task<CategoryPlan> PlanCategoriesAsync(
        Game game,
        DateTime now,
        Dictionary<string, ItemClass> itemClasses,
        CancellationToken cancellationToken)
    {
        var categories = new List<ItemCategory>();
        var byPath = new Dictionary<string, ItemCategory>(StringComparer.Ordinal);
        var identifier = 0;
        foreach (var sample in SampleCatalogue.Categories)
        {
            identifier++;
            var separator = sample.Path.LastIndexOf('/');
            var parent = separator < 0 ? null : byPath[sample.Path[..separator]];
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.ForCategories(game.Identifier, parent?.Identifier),
                sample.Name,
                CategoryEntityType,
                identifier,
                cancellationToken);
            var category = new ItemCategory
            {
                Identifier = identifier,
                CreatedAtUtc = now,
                GameIdentifier = game.Identifier,
                ParentCategoryIdentifier = parent?.Identifier,
                ItemClassIdentifier = sample.ItemClassKey is null ? null : itemClasses[sample.ItemClassKey].Identifier,
                Path = parent is null ? slug.Value : $"{parent.Path}/{slug.Value}",
                Slug = slug.Value,
                Name = sample.Name,
                SortOrder = (short)identifier,
            };
            categories.Add(category);
            byPath[sample.Path] = category;
        }

        return new CategoryPlan(categories, byPath);
    }

    private async Task<Dictionary<string, string>> PlanItemsAsync(Game game, CancellationToken cancellationToken)
    {
        var slugs = new Dictionary<string, string>(StringComparer.Ordinal);
        var identifier = 0;
        foreach (var sample in SampleCatalogue.Items)
        {
            identifier++;
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.ForItems(game.Identifier), sample.Name, ItemEntityType, identifier, cancellationToken);
            slugs[sample.SourceKey] = slug.Value;
        }

        return slugs;
    }

    private async Task<Dictionary<string, string>> PlanCollectionsAsync(Game game, CancellationToken cancellationToken)
    {
        var slugs = new Dictionary<string, string>(StringComparer.Ordinal);
        var identifier = 0;
        foreach (var sample in SampleCatalogue.Collections)
        {
            identifier++;
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.ForCollections(game.Identifier), sample.Name, CollectionEntityType, identifier, cancellationToken);
            slugs[sample.SourceKey] = slug.Value;
        }

        return slugs;
    }

    private async Task<Dictionary<short, string>> AllocateMarketplaceSlugsAsync(CancellationToken cancellationToken)
    {
        var slugs = new Dictionary<short, string>();
        foreach (var sample in SampleCatalogue.Marketplaces)
        {
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.Marketplaces, sample.Name, MarketplaceEntityType, sample.Identifier, cancellationToken);
            slugs[sample.Identifier] = slug.Value;
        }

        return slugs;
    }

    private async Task<Dictionary<short, string>> AllocateIndexSlugsAsync(CancellationToken cancellationToken)
    {
        var slugs = new Dictionary<short, string>();
        foreach (var sample in SampleCatalogue.Indexes)
        {
            var slug = await slugAllocator.AllocateAsync(
                ScopeKeys.Indexes, sample.SlugSourceName, IndexEntityType, sample.Identifier, cancellationToken);
            slugs[sample.Identifier] = slug.Value;
        }

        return slugs;
    }

    private static List<ItemEntry> CreateItems(
        Game game,
        DateTime now,
        Dictionary<string, ItemClass> itemClasses,
        CategoryPlan categoryPlan,
        Dictionary<string, short> rarityIdentifiers,
        Dictionary<string, string> itemSlugs)
    {
        var entries = new List<ItemEntry>(SampleCatalogue.Items.Count);
        var itemIdentifier = 0;
        var variantIdentifier = 0;
        foreach (var sample in SampleCatalogue.Items)
        {
            itemIdentifier++;
            var item = new Item
            {
                Identifier = itemIdentifier,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
                GameIdentifier = game.Identifier,
                ItemClassIdentifier = itemClasses[sample.ClassKey].Identifier,
                CategoryIdentifier = categoryPlan.ByPath[sample.CategoryPath].Identifier,
                RarityIdentifier = sample.RarityKey is null ? null : rarityIdentifiers[sample.RarityKey],
                SourceKey = sample.SourceKey,
                Name = sample.Name,
                Slug = itemSlugs[sample.SourceKey],
                ReleasedOn = sample.ReleasedOn,
                Status = ItemStatus.Active,
                // Our own drawing: the parts that show pictures, such as the market map, work on the sample data too.
                ImageSourceUrl = ItemDrawing.KeyOf(sample.WeaponName is null ? "crate" : "gem", PictureColours[itemIdentifier % PictureColours.Length]),
                AttributesJson = sample.WeaponName is null
                    ? null
                    : GameAttributeSerializer.Serialize(new CounterStrike2ItemAttributes(
                        sample.WeaponName, sample.FinishName, sample.MinimumFloat, sample.MaximumFloat)),
            };

            var variants = new List<ItemVariant>();
            foreach (var variant in SampleCatalogue.GetVariants(sample))
            {
                variantIdentifier++;
                variants.Add(new ItemVariant
                {
                    Identifier = variantIdentifier,
                    CreatedAtUtc = now,
                    ItemIdentifier = itemIdentifier,
                    GameIdentifier = game.Identifier,
                    MarketHashName = variant.MarketHashName,
                    Label = variant.Label,
                    SortOrder = variant.SortOrder,
                    Status = ItemStatus.Active,
                    AttributesJson = GameAttributeSerializer.Serialize(variant.Attributes),
                });
            }

            entries.Add(new ItemEntry(item, variants));
        }

        return entries;
    }

    /// <summary>Allocates the variant slugs of every item (scope <c>item:&lt;identifier&gt;:variant</c>) and writes them onto the variants.</summary>
    private async Task AllocateVariantSlugsAsync(List<ItemEntry> entries, CancellationToken cancellationToken)
    {
        foreach (var entry in entries)
        {
            foreach (var variant in entry.Variants)
            {
                var slug = await slugAllocator.AllocateAsync(
                    ScopeKeys.ForVariants(entry.Item.Identifier), variant.Label, VariantEntityType, variant.Identifier, cancellationToken);
                variant.Slug = slug.Value;
            }
        }
    }

    private static int? SelectDefaultVariant(List<ItemVariant> variants)
    {
        var candidates = variants
            .Select(variant => new DefaultVariantCandidate(
                variant.Identifier,
                GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson)!,
                null))
            .ToList();
        return DefaultVariantSelector.SelectDefault(candidates);
    }

    private static void AddContainers(
        VirtualEconomyIndexDbContext database,
        DateTime now,
        Dictionary<string, Item> itemsByName,
        Dictionary<string, short> rarityIdentifiers)
    {
        var identifier = 0;
        foreach (var sample in SampleCatalogue.Containers)
        {
            identifier++;
            database.Set<Container>().Add(new Container
            {
                Identifier = identifier,
                CreatedAtUtc = now,
                ItemIdentifier = itemsByName[sample.Name].Identifier,
                ContainerType = ContainerType.Case,
                KeyItemIdentifier = sample.KeyName is null ? null : itemsByName[sample.KeyName].Identifier,
                AttributesJson = GameAttributeSerializer.Serialize(new CounterStrike2ContainerAttributes(
                    SampleCatalogue.StatTrakProbability, sample.KeyName is not null)),
            });

            foreach (var contentName in sample.ContentNames)
            {
                var content = itemsByName[contentName];
                var rarityKey = FindSampleItem(content).RarityKey!;
                database.Set<ContainerContent>().Add(new ContainerContent
                {
                    ContainerIdentifier = identifier,
                    ItemIdentifier = content.Identifier,
                    RarityIdentifier = rarityIdentifiers[rarityKey],
                    IsSpecialItem = string.Equals(rarityKey, "RareSpecialItem", StringComparison.Ordinal),
                });
            }

            foreach (var rarity in SampleCatalogue.Rarities)
            {
                database.Set<ContainerRarityOdds>().Add(new ContainerRarityOdds
                {
                    ContainerIdentifier = identifier,
                    RarityIdentifier = rarityIdentifiers[rarity.RarityKey],
                    Probability = SampleCatalogue.RarityOdds[rarity.RarityKey],
                    SourceUrl = SampleCatalogue.RarityOddsSourceUrl,
                });
            }
        }
    }

    private static void AddCollections(
        VirtualEconomyIndexDbContext database,
        Game game,
        DateTime now,
        Dictionary<string, Item> itemsByName,
        Dictionary<string, string> collectionSlugs)
    {
        var identifier = 0;
        foreach (var sample in SampleCatalogue.Collections)
        {
            identifier++;
            database.Set<Collection>().Add(new Collection
            {
                Identifier = identifier,
                CreatedAtUtc = now,
                GameIdentifier = game.Identifier,
                SourceKey = sample.SourceKey,
                Name = sample.Name,
                Slug = collectionSlugs[sample.SourceKey],
                ReleasedOn = sample.ReleasedOn,
            });

            var container = SampleCatalogue.Containers.Single(candidate => candidate.Name == sample.ContainerName);
            foreach (var contentName in container.ContentNames)
            {
                database.Set<CollectionItem>().Add(new CollectionItem
                {
                    CollectionIdentifier = identifier,
                    ItemIdentifier = itemsByName[contentName].Identifier,
                });
            }
        }
    }

    private static void AddMarketplaces(
        VirtualEconomyIndexDbContext database,
        DateTime now,
        Currency dollar,
        Dictionary<short, string> slugs)
    {
        foreach (var sample in SampleCatalogue.Marketplaces)
        {
            database.Set<Marketplace>().Add(new Marketplace
            {
                Identifier = sample.Identifier,
                CreatedAtUtc = now,
                ConnectorName = sample.ConnectorName,
                Slug = slugs[sample.Identifier],
                Name = sample.Name,
                WebsiteUrl = sample.WebsiteUrl,
                MarketplaceType = sample.MarketplaceType,
                QuoteCurrencyIdentifier = dollar.Identifier,
                IsEnabled = true,
                IsDisplayed = true,
                IncludesInReferencePrice = true,
                AllowsApiRedistribution = false,
                PermissionStatus = PermissionStatus.NotAsked,
                SortOrder = sample.Identifier,
            });
        }
    }

    private static void AddIndexes(
        VirtualEconomyIndexDbContext database,
        Game game,
        DateTime now,
        Dictionary<short, string> slugs)
    {
        var baseDate = DateOnly.FromDateTime(now).AddDays(-SampleCatalogue.IndexBaseDateDaysBeforeNow);
        foreach (var sample in SampleCatalogue.Indexes)
        {
            database.Set<MarketIndex>().Add(new MarketIndex
            {
                Identifier = sample.Identifier,
                CreatedAtUtc = now,
                Slug = slugs[sample.Identifier],
                Name = sample.Name,
                ConfigurationKey = slugs[sample.Identifier],
                GameIdentifier = game.Identifier,
                BaseValue = SampleCatalogue.IndexBaseValue,
                BaseDate = baseDate,
                Divisor = 1m,
                Status = IndexStatus.Live,
            });
        }
    }

    /// <summary>Items of a category include the items of its subcategories.</summary>
    private static void UpdateCategoryItemCounts(List<ItemCategory> categories, List<ItemEntry> items)
    {
        foreach (var category in categories)
        {
            category.ItemCount = items.Count(entry =>
            {
                var itemCategory = categories.Single(candidate => candidate.Identifier == entry.Item.CategoryIdentifier);
                return itemCategory.Identifier == category.Identifier
                    || itemCategory.Path.StartsWith(category.Path + "/", StringComparison.Ordinal);
            });
        }
    }

    private sealed record CategoryPlan(List<ItemCategory> Categories, Dictionary<string, ItemCategory> ByPath);

    private sealed record ItemEntry(Item Item, List<ItemVariant> Variants);
}
