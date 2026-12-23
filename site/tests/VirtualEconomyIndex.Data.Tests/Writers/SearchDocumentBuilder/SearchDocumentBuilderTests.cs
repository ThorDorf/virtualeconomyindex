using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.SearchDocumentBuilder;

/// <summary>DAT-031 step 4: the search document builder against the MySQL container.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SearchDocumentBuilderTests : IAsyncLifetime
{
    private const string GameSlug = "searchbuilder";
    private const string Prefix = "searchbuilder-";

    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly MySqlContainerFixture fixture;

    public SearchDocumentBuilderTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return ClearAsync();
    }

    public Task DisposeAsync()
    {
        return ClearAsync();
    }

    [Fact]
    public async Task AnItemGetsOneDocumentWithItsPathAndSearchTextAndPopularity()
    {
        var seeded = await SeedCatalogueAsync();

        var changed = await RebuildAsync(SearchDocumentType.Item);

        Assert.True(changed > 0);
        var document = await SingleDocumentAsync(SearchDocumentType.Item, seeded.ItemIdentifier);
        Assert.Equal("AK-47 | Redline", document.Title);
        Assert.Equal($"/{GameSlug}/items/ak-47-redline/", document.UrlPath);
        Assert.Equal(seeded.GameIdentifier, document.GameIdentifier);
        Assert.Equal("redline.png", document.ImageFileName);
        Assert.Equal(70, document.PopularityScore);
        Assert.Contains("Rifle", document.SearchText, StringComparison.Ordinal);
        Assert.StartsWith("AK47 Redline ", document.SearchText, StringComparison.Ordinal);
        Assert.Contains("Classified", document.SearchText, StringComparison.Ordinal);
        Assert.Contains("StatTrak FieldTested", document.SearchText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AContainerItemIsTypedContainerAndNotItem()
    {
        var seeded = await SeedCatalogueAsync();

        await RebuildAsync(SearchDocumentType.Item);
        await RebuildAsync(SearchDocumentType.Container);

        await using var context = fixture.CreateContext();
        Assert.False(await context.Set<SearchDocument>().AnyAsync(document =>
            document.DocumentType == SearchDocumentType.Item && document.EntityIdentifier == seeded.CaseIdentifier));
        // The search reads price and picture by the identifier of the container, which is not that of its item.
        var containerIdentifier = (await context.Set<Container>().SingleAsync(candidate => candidate.ItemIdentifier == seeded.CaseIdentifier)).Identifier;
        Assert.NotEqual(seeded.CaseIdentifier, containerIdentifier);
        var container = await SingleDocumentAsync(SearchDocumentType.Container, containerIdentifier);
        Assert.Equal($"/{GameSlug}/cases/kilowatt-case/", container.UrlPath);
        Assert.Contains("Case", container.SearchText, StringComparison.Ordinal);
        Assert.Contains("Container", container.SearchText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AGameIsFoundUnderItsNameAndShortName()
    {
        var seeded = await SeedCatalogueAsync();

        await RebuildAsync(SearchDocumentType.Game);

        await using var context = fixture.CreateContext();
        var game = await context.Set<Game>().SingleAsync(candidate => candidate.Slug == GameSlug);
        var document = await SingleDocumentAsync(SearchDocumentType.Game, seeded.GameIdentifier);
        Assert.Equal($"/{GameSlug}/", document.UrlPath);
        Assert.Equal(game.Name, document.Title);
        Assert.EndsWith($" {game.ShortName} {GameSlug}", document.SearchText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AListOfItemsIsNamedAfterItsGameAndCategory()
    {
        await SeedCatalogueAsync();

        await RebuildAsync(SearchDocumentType.ItemList);

        await using var context = fixture.CreateContext();
        var game = await context.Set<Game>().SingleAsync(candidate => candidate.Slug == GameSlug);
        var category = await context.Set<ItemCategory>().FirstAsync(candidate => candidate.GameIdentifier == game.Identifier);
        var document = await SingleDocumentAsync(SearchDocumentType.ItemList, category.Identifier);
        Assert.Equal($"{game.ShortName} {category.Name}", document.Title);
        Assert.Equal($"/{GameSlug}/{category.Path}/", document.UrlPath);
        var cases = await SingleDocumentAsync(SearchDocumentType.ItemList, -game.Identifier);
        Assert.Equal($"{game.ShortName} Cases", cases.Title);
        Assert.Equal($"/{GameSlug}/cases/", cases.UrlPath);
    }

    [Fact]
    public async Task ACollectionDocumentCountsItsItems()
    {
        var seeded = await SeedCatalogueAsync();

        await RebuildAsync(SearchDocumentType.Collection);

        var document = await SingleDocumentAsync(SearchDocumentType.Collection, seeded.CollectionIdentifier);
        Assert.Equal($"/{GameSlug}/collections/the-phoenix-collection/", document.UrlPath);
        Assert.Equal(1, document.PopularityScore);
    }

    [Fact]
    public async Task ADraftContentPageGetsNoDocumentAndAPublishedOneDoes()
    {
        var seeded = await SeedCatalogueAsync();

        await RebuildAsync(SearchDocumentType.Content);

        await using var context = fixture.CreateContext();
        Assert.False(await context.Set<SearchDocument>().AnyAsync(document =>
            document.DocumentType == SearchDocumentType.Content && document.EntityIdentifier == seeded.DraftContentIdentifier));
        var published = await SingleDocumentAsync(SearchDocumentType.Content, seeded.ContentIdentifier);
        Assert.Equal("What is float value", published.Title);
        Assert.Equal("What is float value How wear changes the price of a skin", published.SearchText);
        Assert.Equal("/learn/searchbuilder-what-is-float-value/", published.UrlPath);
        Assert.Equal(0, published.PopularityScore);
    }

    [Fact]
    public async Task ALiveIndexAndADisplayedMarketplaceGetDocumentsAndOthersDoNot()
    {
        var seeded = await SeedCatalogueAsync();

        await RebuildAsync(SearchDocumentType.Marketplace);
        await RebuildAsync(SearchDocumentType.Index);

        var marketplace = await SingleDocumentAsync(SearchDocumentType.Marketplace, seeded.MarketplaceIdentifier);
        Assert.Equal("/marketplaces/searchbuilder-skinport/", marketplace.UrlPath);
        Assert.Equal(1000, marketplace.PopularityScore);
        var index = await SingleDocumentAsync(SearchDocumentType.Index, seeded.IndexIdentifier);
        Assert.Equal("/indexes/searchbuilder-cs2-100/", index.UrlPath);
        Assert.Equal(1000, index.PopularityScore);
        await using var context = fixture.CreateContext();
        Assert.False(await context.Set<SearchDocument>().AnyAsync(document =>
            document.DocumentType == SearchDocumentType.Index && document.EntityIdentifier == seeded.DraftIndexIdentifier));
    }

    [Fact]
    public async Task ASecondRunReturnsZeroAndChangesNothing()
    {
        await SeedCatalogueAsync();
        foreach (var documentType in Enum.GetValues<SearchDocumentType>())
        {
            await RebuildAsync(documentType);
        }

        var before = await ReadDocumentsAsync();
        foreach (var documentType in Enum.GetValues<SearchDocumentType>())
        {
            Assert.Equal(0, await RebuildAsync(documentType));
        }

        var after = await ReadDocumentsAsync();
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task RenamingAnItemUpdatesItsDocument()
    {
        var seeded = await SeedCatalogueAsync();
        await RebuildAsync(SearchDocumentType.Item);

        await using (var context = fixture.CreateContext())
        {
            var item = await context.Set<Item>().SingleAsync(candidate => candidate.Identifier == seeded.ItemIdentifier);
            item.Name = "AK-47 | Redline Reforged";
            item.Slug = "ak-47-redline-reforged";
            await context.SaveChangesAsync();
        }

        var changed = await RebuildAsync(SearchDocumentType.Item);

        Assert.True(changed > 0);
        var document = await SingleDocumentAsync(SearchDocumentType.Item, seeded.ItemIdentifier);
        Assert.Equal("AK-47 | Redline Reforged", document.Title);
        Assert.Equal($"/{GameSlug}/items/ak-47-redline-reforged/", document.UrlPath);
    }

    [Fact]
    public async Task AnUndisplayedMarketplaceLosesItsDocument()
    {
        var seeded = await SeedCatalogueAsync();
        await RebuildAsync(SearchDocumentType.Marketplace);
        await SingleDocumentAsync(SearchDocumentType.Marketplace, seeded.MarketplaceIdentifier);

        await using (var context = fixture.CreateContext())
        {
            var marketplace = await context.Set<Marketplace>().SingleAsync(candidate => candidate.Identifier == seeded.MarketplaceIdentifier);
            marketplace.IsDisplayed = false;
            await context.SaveChangesAsync();
        }

        var changed = await RebuildAsync(SearchDocumentType.Marketplace);

        Assert.True(changed > 0);
        await using var verification = fixture.CreateContext();
        Assert.False(await verification.Set<SearchDocument>().AnyAsync(document =>
            document.DocumentType == SearchDocumentType.Marketplace && document.EntityIdentifier == seeded.MarketplaceIdentifier));
    }

    [Fact]
    public async Task APartOfAWordFindsTheItemByFullTextSearch()
    {
        var seeded = await SeedCatalogueAsync();
        await RebuildAsync(SearchDocumentType.Item);

        await using var context = fixture.CreateContext();
        var titles = await context.Database
            .SqlQueryRaw<string>(
                "SELECT title AS Value FROM search_documents WHERE MATCH(title, search_text) AGAINST ('redl' IN NATURAL LANGUAGE MODE) AND document_type = 'Item'")
            .ToListAsync();

        Assert.Contains("AK-47 | Redline", titles);
        Assert.NotEqual(0, seeded.ItemIdentifier);
    }

    [Fact]
    public async Task EachTypeIsRebuiltWithAtMostTwoStatements()
    {
        await SeedCatalogueAsync();
        foreach (var documentType in Enum.GetValues<SearchDocumentType>())
        {
            fixture.StatementCounter.Reset();

            await RebuildAsync(documentType);

            Assert.True(
                fixture.StatementCounter.Count <= 2,
                $"{documentType} used {fixture.StatementCounter.Count} statements.");
        }
    }

    [Fact]
    public async Task SearchTextIsCutToOneThousandCharacters()
    {
        var seeded = await SeedCatalogueAsync();
        await using (var context = fixture.CreateContext())
        {
            context.Set<ItemVariant>().Add(new ItemVariant
            {
                ItemIdentifier = seeded.ItemIdentifier,
                GameIdentifier = seeded.GameIdentifier,
                Slug = "long",
                Label = new string('x', 100),
                SortOrder = 9,
                Status = ItemStatus.Active,
                CreatedAtUtc = Now,
            });
            await context.SaveChangesAsync();
        }

        await RebuildAsync(SearchDocumentType.Item);

        var document = await SingleDocumentAsync(SearchDocumentType.Item, seeded.ItemIdentifier);
        Assert.True(document.SearchText.Length <= 1000);
    }

    private async Task<int> RebuildAsync(SearchDocumentType documentType)
    {
        await using var context = fixture.CreateContext();
        var builder = new Data.Writers.SearchDocumentBuilder(
            context,
            new FixedTimeProvider(Now),
            NullLogger<Data.Writers.SearchDocumentBuilder>.Instance);
        return await builder.RebuildAsync(documentType, CancellationToken.None);
    }

    private async Task<SearchDocument> SingleDocumentAsync(SearchDocumentType documentType, int entityIdentifier)
    {
        await using var context = fixture.CreateContext();
        return await context.Set<SearchDocument>().AsNoTracking().SingleAsync(document =>
            document.DocumentType == documentType && document.EntityIdentifier == entityIdentifier);
    }

    private async Task<List<string>> ReadDocumentsAsync()
    {
        await using var context = fixture.CreateContext();
        var documents = await context.Set<SearchDocument>().AsNoTracking()
            .OrderBy(document => document.Identifier)
            .ToListAsync();
        return documents
            .Select(document => $"{document.Identifier}|{document.DocumentType}|{document.EntityIdentifier}|{document.GameIdentifier}|{document.Title}|{document.SearchText}|{document.UrlPath}|{document.ImageFileName}|{document.PopularityScore}")
            .ToList();
    }

    private async Task<Seeded> SeedCatalogueAsync()
    {
        await using var context = fixture.CreateContext();

        var currency = new Currency { Code = "SBT", Name = "Search builder dollar", Symbol = "$", CurrencyType = CurrencyType.Fiat, DecimalPlaces = 2, IsSelectable = false, SortOrder = 1, CreatedAtUtc = Now };
        var game = new Game { Slug = GameSlug, Name = "Search builder game", ShortName = "SBG", EconomyType = EconomyType.SteamCommunityMarket, IsReleased = true, SortOrder = 1, CreatedAtUtc = Now };
        context.AddRange(currency, game);
        await context.SaveChangesAsync();

        var weaponClass = new ItemClass { GameIdentifier = game.Identifier, ClassKey = "WeaponSkin", Name = "Weapon skin", PluralName = "Weapon skins", TemplateName = ItemClassTemplate.Item, SortOrder = 1, CreatedAtUtc = Now };
        var containerClass = new ItemClass { GameIdentifier = game.Identifier, ClassKey = "Container", Name = "Container", PluralName = "Containers", TemplateName = ItemClassTemplate.Container, SortOrder = 2, CreatedAtUtc = Now };
        var rarity = new Rarity { GameIdentifier = game.Identifier, RarityKey = "Classified", Name = "Classified", ColourHex = "#d32ce6", SortOrder = 1, CreatedAtUtc = Now };
        var parentCategory = new ItemCategory { GameIdentifier = game.Identifier, Path = "rifles", Slug = "rifles", Name = "Rifle", SortOrder = 1, CreatedAtUtc = Now };
        context.AddRange(weaponClass, containerClass, rarity, parentCategory);
        await context.SaveChangesAsync();

        var childCategory = new ItemCategory { GameIdentifier = game.Identifier, ParentCategoryIdentifier = parentCategory.Identifier, Path = "rifles/ak-47", Slug = "ak-47", Name = "AK-47", SortOrder = 1, CreatedAtUtc = Now };
        context.Add(childCategory);
        await context.SaveChangesAsync();

        var item = new Item
        {
            GameIdentifier = game.Identifier,
            ItemClassIdentifier = weaponClass.Identifier,
            CategoryIdentifier = childCategory.Identifier,
            RarityIdentifier = rarity.Identifier,
            SourceKey = "searchbuilder-redline",
            Name = "AK-47 | Redline",
            Slug = "ak-47-redline",
            ImageFileName = "redline.png",
            Status = ItemStatus.Active,
            UpdatedAtUtc = Now,
            CreatedAtUtc = Now,
        };
        var caseItem = new Item
        {
            GameIdentifier = game.Identifier,
            ItemClassIdentifier = containerClass.Identifier,
            SourceKey = "searchbuilder-kilowatt-case",
            Name = "Kilowatt Case",
            Slug = "kilowatt-case",
            Status = ItemStatus.Active,
            UpdatedAtUtc = Now,
            CreatedAtUtc = Now,
        };
        context.AddRange(item, caseItem);
        await context.SaveChangesAsync();

        var variant = new ItemVariant { ItemIdentifier = item.Identifier, GameIdentifier = game.Identifier, MarketHashName = "searchbuilder AK-47 | Redline (Field-Tested)", Slug = "field-tested", Label = "Field-Tested", SortOrder = 1, Status = ItemStatus.Active, CreatedAtUtc = Now };
        var statTrakVariant = new ItemVariant { ItemIdentifier = item.Identifier, GameIdentifier = game.Identifier, MarketHashName = "searchbuilder StatTrak AK-47 | Redline (Field-Tested)", Slug = "stattrak-field-tested", Label = "StatTrak FieldTested", SortOrder = 2, Status = ItemStatus.Active, CreatedAtUtc = Now };
        context.AddRange(variant, statTrakVariant);
        await context.SaveChangesAsync();

        item.DefaultVariantIdentifier = variant.Identifier;
        context.Add(new ReferencePrice { VariantIdentifier = variant.Identifier, Price = 31.65m, MarketplaceCount = 4, TotalQuantity = 165, ListedValue = 5741.45m, LiquidityScore = 70, PriceChangedAtUtc = Now, CalculatedAtUtc = Now });
        context.Add(new Container { ItemIdentifier = caseItem.Identifier, ContainerType = ContainerType.Case, CreatedAtUtc = Now });

        var collection = new Collection { GameIdentifier = game.Identifier, SourceKey = "searchbuilder-phoenix", Name = "The Phoenix Collection", Slug = "the-phoenix-collection", CreatedAtUtc = Now };
        context.Add(collection);
        await context.SaveChangesAsync();
        context.Add(new CollectionItem { CollectionIdentifier = collection.Identifier, ItemIdentifier = item.Identifier });

        var marketplace = new Marketplace { ConnectorName = "SearchBuilderSkinport", Slug = Prefix + "skinport", Name = "Skinport", WebsiteUrl = "https://example.test", MarketplaceType = MarketplaceType.PeerToPeer, QuoteCurrencyIdentifier = currency.Identifier, IsEnabled = true, IsDisplayed = true, IncludesInReferencePrice = true, PermissionStatus = PermissionStatus.NotAsked, SortOrder = 1, CreatedAtUtc = Now };
        var liveIndex = new MarketIndex { Slug = Prefix + "cs2-100", Name = "VEI CS2 100", ConfigurationKey = Prefix + "cs2-100", GameIdentifier = game.Identifier, BaseValue = 1000m, BaseDate = new DateOnly(2026, 9, 3), Divisor = 1m, Status = IndexStatus.Live, CreatedAtUtc = Now };
        var draftIndex = new MarketIndex { Slug = Prefix + "draft", Name = "Draft index", ConfigurationKey = Prefix + "draft", GameIdentifier = game.Identifier, BaseValue = 1000m, BaseDate = new DateOnly(2026, 9, 3), Divisor = 1m, Status = IndexStatus.Draft, CreatedAtUtc = Now };
        var published = new ContentPage { ContentType = ContentType.Article, SourcePath = "learn/" + Prefix + "what-is-float-value.md", UrlPath = "/learn/" + Prefix + "what-is-float-value/", Title = "What is float value", Description = "How wear changes the price of a skin.", UpdatedOn = new DateOnly(2027, 1, 1), IsDraft = false, ContentHash = new string('a', 64), CreatedAtUtc = Now };
        var draft = new ContentPage { ContentType = ContentType.Article, SourcePath = "learn/" + Prefix + "draft.md", UrlPath = "/learn/" + Prefix + "draft/", Title = "A draft", Description = "Not ready.", UpdatedOn = new DateOnly(2027, 1, 1), IsDraft = true, ContentHash = new string('b', 64), CreatedAtUtc = Now };
        context.AddRange(marketplace, liveIndex, draftIndex, published, draft);
        await context.SaveChangesAsync();

        return new Seeded(
            game.Identifier,
            item.Identifier,
            caseItem.Identifier,
            collection.Identifier,
            marketplace.Identifier,
            liveIndex.Identifier,
            draftIndex.Identifier,
            published.Identifier,
            draft.Identifier);
    }

    private async Task ClearAsync()
    {
        await using var context = fixture.CreateContext();
        string[] statements =
        [
            "DELETE FROM search_documents",
            "UPDATE items SET default_variant_identifier = NULL WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder')",
            "DELETE FROM reference_prices WHERE variant_identifier IN (SELECT identifier FROM item_variants WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder'))",
            "DELETE FROM containers WHERE item_identifier IN (SELECT identifier FROM items WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder'))",
            "DELETE FROM collection_items WHERE collection_identifier IN (SELECT identifier FROM collections WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder'))",
            "DELETE FROM collections WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder')",
            "DELETE FROM item_variants WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder')",
            "DELETE FROM items WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder')",
            "DELETE FROM item_categories WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder') AND parent_category_identifier IS NOT NULL",
            "DELETE FROM item_categories WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder')",
            "DELETE FROM rarities WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder')",
            "DELETE FROM item_classes WHERE game_identifier IN (SELECT identifier FROM games WHERE slug = 'searchbuilder')",
            "DELETE FROM indexes WHERE slug LIKE 'searchbuilder-%'",
            "DELETE FROM content_pages WHERE source_path LIKE 'learn/searchbuilder-%'",
            "DELETE FROM marketplaces WHERE slug LIKE 'searchbuilder-%'",
            "DELETE FROM games WHERE slug = 'searchbuilder'",
            "DELETE FROM currencies WHERE code = 'SBT'",
        ];
        foreach (var statement in statements)
        {
            await context.Database.ExecuteSqlRawAsync(statement);
        }
    }

    private sealed record Seeded(
        short GameIdentifier,
        int ItemIdentifier,
        int CaseIdentifier,
        int CollectionIdentifier,
        short MarketplaceIdentifier,
        short IndexIdentifier,
        short DraftIndexIdentifier,
        int ContentIdentifier,
        int DraftContentIdentifier);

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }
}
