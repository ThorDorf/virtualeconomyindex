using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MagicTheGatheringCatalogueImportJob;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MagicTheGatheringCatalogueImportJobIntegrationTests : IClassFixture<MagicTheGatheringDatabaseReset>, IAsyncLifetime
{
    private const string GameSlug = "test-mtg";

    private const string MarketplaceSlug = "test-scryfall";

    private static readonly string[] CatalogueTableNames =
    [
        "marketplace_variant_mappings", "item_variants", "items", "item_categories", "rarities", "slugs", "cache_invalidation_events",
    ];

    private readonly DatabaseFixture fixture;

    public MagicTheGatheringCatalogueImportJobIntegrationTests(DatabaseFixture fixture, MagicTheGatheringDatabaseReset reset)
    {
        this.fixture = fixture;
        reset.Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        await database.Database.OpenConnectionAsync();
        await database.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 0");
        foreach (var tableName in CatalogueTableNames)
        {
#pragma warning disable EF1002 // The table names are constants of this class.
            await database.Database.ExecuteSqlRawAsync($"TRUNCATE TABLE `{tableName}`");
#pragma warning restore EF1002
        }

        await database.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 1");
        await database.Database.CloseConnectionAsync();

        await EnsureTestRowsAsync(database);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task TheFirstImportCreatesRaritiesCategoriesItemsVariantsMappingsAndSlugs()
    {
        var result = await RunToCompletionAsync(new FakePilotCardListSource(StandardCards()));

        Assert.True(result.IsComplete);
        Assert.Contains("rarities: 4 added", result.Summary, StringComparison.Ordinal);
        Assert.Contains("item_categories: 3 added", result.Summary, StringComparison.Ordinal);
        Assert.Contains("items: 4 added, 0 changed, 0 unchanged", result.Summary, StringComparison.Ordinal);
        Assert.Contains("item_variants: 4 added", result.Summary, StringComparison.Ordinal);
        Assert.Contains("marketplace_variant_mappings: 4 added", result.Summary, StringComparison.Ordinal);

        await using var scope = await CreateScopeAsync();
        var database = scope.Database;
        var items = await ReadItemsAsync(database);
        Assert.Equal(["lightning-bolt", "birds-of-paradise", "wrath-of-god", "sol-ring"], items.Values.OrderBy(item => item.Identifier).Select(item => item.Slug));
        Assert.All(items.Values, item => Assert.Equal("Card", item.ClassKey));
        Assert.Equal("instants", items["oracle-bolt"].CategoryPath);
        Assert.Equal("creatures", items["oracle-birds"].CategoryPath);
        Assert.Equal("sorceries", items["oracle-wrath"].CategoryPath);
        Assert.Null(items["oracle-sol-ring"].CategoryPath);
        Assert.Equal("common", items["oracle-bolt"].RarityKey);
        Assert.Equal("uncommon", items["oracle-sol-ring"].RarityKey);
        Assert.Equal("Active", items["oracle-bolt"].Status);
        Assert.All(items.Values, item => Assert.Null(item.ImageSourceUrl));

        var variants = await database.Set<ItemVariant>().AsNoTracking().ToListAsync();
        Assert.Equal(4, variants.Count);
        Assert.All(variants, variant =>
        {
            Assert.Equal("standard", variant.Slug);
            Assert.Null(variant.MarketHashName);
            Assert.Equal(ItemStatus.Active, variant.Status);
        });
        Assert.Equal(variants.Single(variant => variant.ItemIdentifier == items["oracle-bolt"].Identifier).Identifier, items["oracle-bolt"].DefaultVariantIdentifier);
        var boltPrinting = GameAttributeSerializer.Deserialize<MagicTheGatheringPrinting>(
            variants.Single(variant => variant.ItemIdentifier == items["oracle-bolt"].Identifier).AttributesJson);
        Assert.Equal(new MagicTheGatheringPrinting("card-bolt", "m10", "Magic 2010", "146", MagicTheGatheringFinish.NonFoil), boltPrinting);

        var mappings = await database.Set<MarketplaceVariantMapping>().AsNoTracking().ToListAsync();
        Assert.Equal(["card-birds", "card-bolt", "card-sol-ring", "card-wrath"], mappings.Select(mapping => mapping.ExternalItemIdentifier).Order(StringComparer.Ordinal));
        var marketplaceIdentifier = await database.Set<Marketplace>().AsNoTracking().Where(marketplace => marketplace.Slug == MarketplaceSlug).Select(marketplace => marketplace.Identifier).SingleAsync();
        Assert.All(mappings, mapping => Assert.Equal(marketplaceIdentifier, mapping.MarketplaceIdentifier));
        Assert.Equal(
            variants.Single(variant => variant.ItemIdentifier == items["oracle-birds"].Identifier).Identifier,
            mappings.Single(mapping => mapping.ExternalItemIdentifier == "card-birds").VariantIdentifier);

        var categories = await database.Set<ItemCategory>().AsNoTracking().ToDictionaryAsync(category => category.Path);
        Assert.Equal(["creatures", "instants", "sorceries"], categories.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(1, categories["creatures"].ItemCount);
        Assert.All(categories.Values, category => Assert.Null(category.ParentCategoryIdentifier));

        var rarities = await database.Set<Rarity>().AsNoTracking().ToDictionaryAsync(rarity => rarity.RarityKey);
        Assert.Equal(["common", "mythic", "rare", "uncommon"], rarities.Keys.Order(StringComparer.Ordinal));
        Assert.Equal("#bf4427", rarities["mythic"].ColourHex);

        Assert.Equal(4, await database.Set<SlugRecord>().CountAsync(record => record.EntityType == "Item"));
        Assert.Equal(4, await database.Set<SlugRecord>().CountAsync(record => record.EntityType == "ItemVariant"));
        Assert.Equal(3, await database.Set<SlugRecord>().CountAsync(record => record.EntityType == "ItemCategory"));
        Assert.Equal(1, await CountCacheEventsAsync(database));
    }

    [Fact]
    public async Task ASecondImportOfTheSameListChangesNothing()
    {
        var source = new FakePilotCardListSource(StandardCards());
        await RunToCompletionAsync(source);
        var before = await ReadAllRowsAsync();

        var second = await RunToCompletionAsync(source);

        Assert.Contains("rarities: 0 added, 0 changed, 4 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Contains("item_categories: 0 added, 0 changed, 3 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Contains("items: 0 added, 0 changed, 4 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Contains("item_variants: 0 added, 0 changed, 4 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Contains("marketplace_variant_mappings: 0 added, 0 changed, 4 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Equal(0, second.ProcessedCount);
        Assert.Equal(before, await ReadAllRowsAsync());
        await using var scope = await CreateScopeAsync();
        Assert.Equal(1, await CountCacheEventsAsync(scope.Database));
    }

    [Fact]
    public async Task TwoCardsWithTheSameNameGetTwoOnTheSecondSlug()
    {
        var cards = StandardCards().ToList();
        cards.Add(Card("card-bolt-2", "oracle-bolt-2", "Lightning Bolt", "Instant", "rare", 5));

        await RunToCompletionAsync(new FakePilotCardListSource(cards));

        await using var scope = await CreateScopeAsync();
        var items = await ReadItemsAsync(scope.Database);
        Assert.Equal("lightning-bolt", items["oracle-bolt"].Slug);
        Assert.Equal("lightning-bolt-2", items["oracle-bolt-2"].Slug);
    }

    [Fact]
    public async Task ARenamedCardKeepsItsSlug()
    {
        var source = new FakePilotCardListSource(StandardCards());
        await RunToCompletionAsync(source);

        source.Cards = StandardCards().Select(card => card.OracleIdentifier == "oracle-bolt" ? card with { Name = "Lightning Bolt Renamed" } : card).ToList();
        var second = await RunToCompletionAsync(source);

        Assert.Contains("items: 0 added, 1 changed, 3 unchanged", second.Summary, StringComparison.Ordinal);
        await using var scope = await CreateScopeAsync();
        var item = (await ReadItemsAsync(scope.Database))["oracle-bolt"];
        Assert.Equal("Lightning Bolt Renamed", item.Name);
        Assert.Equal("lightning-bolt", item.Slug);
    }

    [Fact]
    public async Task AnImportCutIntoManyStepsGivesTheSameRows()
    {
        var steps = await RunToCompletionAsync(new FakePilotCardListSource(StandardCards()), deadlineInThePast: true, batchSize: 1);

        Assert.True(steps.IsComplete);
        Assert.Contains("items: 4 added, 0 changed, 0 unchanged", steps.Summary, StringComparison.Ordinal);
        Assert.Contains("marketplace_variant_mappings: 4 added", steps.Summary, StringComparison.Ordinal);
        var second = await RunToCompletionAsync(new FakePilotCardListSource(StandardCards()));
        Assert.Contains("items: 0 added, 0 changed, 4 unchanged", second.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FewerCardsThanTheMinimumAbortsAndWritesNothing()
    {
        var source = new FakePilotCardListSource(StandardCards());

        await Assert.ThrowsAsync<CatalogueImportException>(() => RunToCompletionAsync(source, minimumCards: 5));

        await using var scope = await CreateScopeAsync();
        Assert.Equal(0, await scope.Database.Set<Item>().CountAsync());
        Assert.Equal(0, await scope.Database.Set<Rarity>().CountAsync());
        Assert.Equal(0, await scope.Database.Set<ItemCategory>().CountAsync());
    }

    [Fact]
    public async Task WhileNoGameRowHasTheSlugTheJobDoesNothing()
    {
        var result = await RunToCompletionAsync(new FakePilotCardListSource(StandardCards()), gameSlug: "test-no-such-game");

        Assert.True(result.IsComplete);
        Assert.Equal("game missing", result.Summary);
        await using var scope = await CreateScopeAsync();
        Assert.Equal(0, await scope.Database.Set<Item>().CountAsync());
    }

    [Fact]
    public void TheModuleRegistersTheJobAndTheCommand()
    {
        using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IPilotCardListSource>(new FakePilotCardListSource(StandardCards()));
            services.AddMagicTheGatheringCatalogueImportJob(CreateConfiguration(null, null, null));
            services.AddSingleton<IConnectorDataDirectory>(new StubConnectorDataDirectory());
        });
        using var scope = provider.CreateScope();

        Assert.Contains(scope.ServiceProvider.GetServices<IBackgroundJob>(), job => job.Name == "MagicTheGatheringCatalogueImportJob");
        Assert.Contains(
            scope.ServiceProvider.GetServices<VirtualEconomyIndex.Data.Composition.Commands.IHostCommand>(),
            command => command.Name == "select-magic-pilot-cards");
    }

    [Fact]
    public void TheFragmentSwitchesTheJobOffAndSetsTheGameAndTheNumbers()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.MagicTheGatheringCatalogueImportJob.json"), optional: false)
            .Build();

        Assert.Equal("false", configuration["Jobs:MagicTheGatheringCatalogueImportJob:Enabled"], ignoreCase: true);
        Assert.Equal("04:30", configuration["Jobs:MagicTheGatheringCatalogueImportJob:DailyAtUtc"]);
        Assert.Equal("400", configuration["CatalogueImport:MagicTheGathering:MaximumCards"]);
        Assert.Equal("300", configuration["CatalogueImport:MagicTheGathering:MinimumCards"]);
        Assert.Equal("1.00", configuration["CatalogueImport:MagicTheGathering:MinimumPriceUnitedStatesDollars"]);
    }

    private static List<PilotCard> StandardCards() =>
    [
        Card("card-bolt", "oracle-bolt", "Lightning Bolt", "Instant", "common", 1000, setCode: "m10", setName: "Magic 2010", collectorNumber: "146"),
        Card("card-birds", "oracle-birds", "Birds of Paradise", "Creature — Bird", "rare", 1008),
        Card("card-wrath", "oracle-wrath", "Wrath of God", "Sorcery", "rare", 1009),
        Card("card-sol-ring", "oracle-sol-ring", "Sol Ring", "Battle — Siege", "uncommon", 1011),
    ];

    private static PilotCard Card(
        string identifier,
        string oracleIdentifier,
        string name,
        string typeLine,
        string rarity,
        int rank,
        string setCode = "set",
        string setName = "Set",
        string collectorNumber = "1") =>
        new(identifier, oracleIdentifier, name, setCode, setName, collectorNumber, rarity, typeLine, "{R}", ["R"], rank);

    private static IConfiguration CreateConfiguration(string? gameSlug, int? batchSize, int? minimumCards)
    {
        var overrides = new Dictionary<string, string?>
        {
            ["CatalogueImport:MagicTheGathering:GameSlug"] = gameSlug ?? GameSlug,
            ["CatalogueImport:MagicTheGathering:MarketplaceSlug"] = MarketplaceSlug,
            ["CatalogueImport:MagicTheGathering:MinimumCards"] = (minimumCards ?? 1).ToString(CultureInfo.InvariantCulture),
        };
        if (batchSize is not null)
        {
            overrides["CatalogueImport:MagicTheGathering:BatchSize"] = batchSize.Value.ToString(CultureInfo.InvariantCulture);
        }

        return new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.MagicTheGatheringCatalogueImportJob.json"), optional: false)
            .AddInMemoryCollection(overrides)
            .Build();
    }

    /// <summary>Calls the job, passing back its saved state, until it completes; returns the last result.</summary>
    private async Task<JobStepResult> RunToCompletionAsync(
        FakePilotCardListSource source,
        bool deadlineInThePast = false,
        int? batchSize = null,
        int? minimumCards = null,
        string? gameSlug = null)
    {
        var configuration = CreateConfiguration(gameSlug, batchSize, minimumCards);
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IPilotCardListSource>(source);
            services.AddMagicTheGatheringCatalogueImportJob(configuration);
        });

        string? savedState = null;
        for (var call = 0; call < 200; call++)
        {
            await using var scope = provider.CreateAsyncScope();
            var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(job => job.Name == "MagicTheGatheringCatalogueImportJob");
            var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
            var deadline = deadlineInThePast ? now.AddSeconds(-1) : now.AddMinutes(10);
            var result = await job.RunStepAsync(new JobStepContext(1, now, deadline, now, null, savedState), CancellationToken.None);
            if (result.IsComplete)
            {
                return result;
            }

            savedState = result.SavedState;
        }

        throw new InvalidOperationException("The job did not complete in 200 calls.");
    }

    private static async Task EnsureTestRowsAsync(VirtualEconomyIndexDbContext database)
    {
        var nowUtc = DatabaseFixture.SampleNowUtc;
        var game = await database.Set<Game>().FirstOrDefaultAsync(candidate => candidate.Slug == GameSlug);
        if (game is null)
        {
            game = new Game
            {
                Slug = GameSlug,
                Name = "Test Magic",
                ShortName = "Test Magic",
                EconomyType = EconomyType.TradingCards,
                IsReleased = false,
                SortOrder = 900,
                CreatedAtUtc = nowUtc,
            };
            database.Set<Game>().Add(game);
            await database.SaveChangesAsync();
        }

        if (!await database.Set<ItemClass>().AnyAsync(candidate => candidate.GameIdentifier == game.Identifier && candidate.ClassKey == "Card"))
        {
            database.Set<ItemClass>().Add(new ItemClass
            {
                GameIdentifier = game.Identifier,
                ClassKey = "Card",
                Name = "Card",
                PluralName = "Cards",
                TemplateName = ItemClassTemplate.Item,
                SortOrder = 0,
                CreatedAtUtc = nowUtc,
            });
            await database.SaveChangesAsync();
        }

        if (!await database.Set<Marketplace>().AnyAsync(candidate => candidate.Slug == MarketplaceSlug))
        {
            var currencyIdentifier = await database.Set<Currency>().AsNoTracking().OrderBy(currency => currency.Identifier).Select(currency => currency.Identifier).FirstAsync();
            database.Set<Marketplace>().Add(new Marketplace
            {
                CreatedAtUtc = nowUtc,
                ConnectorName = "TestScryfall",
                Slug = MarketplaceSlug,
                Name = "Test Scryfall",
                WebsiteUrl = "https://example.invalid/",
                MarketplaceType = MarketplaceType.PriceAggregator,
                QuoteCurrencyIdentifier = currencyIdentifier,
                PermissionStatus = PermissionStatus.NotAsked,
                SortOrder = 900,
            });
            await database.SaveChangesAsync();
        }
    }

    private async Task<TestScope> CreateScopeAsync()
    {
        var provider = fixture.CreateServiceProvider(_ => { });
        var scope = provider.CreateAsyncScope();
        await Task.CompletedTask;
        return new TestScope(provider, scope);
    }

    private static async Task<Dictionary<string, StoredItem>> ReadItemsAsync(VirtualEconomyIndexDbContext database) =>
        await database.Set<Item>().AsNoTracking()
            .Select(item => new StoredItem(
                item.Identifier,
                item.SourceKey,
                item.Name,
                item.Slug,
                item.ItemClass!.ClassKey,
                item.Category == null ? null : item.Category.Path,
                item.Rarity == null ? null : item.Rarity.RarityKey,
                item.ImageSourceUrl,
                item.Status.ToString(),
                item.DefaultVariantIdentifier))
            .ToDictionaryAsync(item => item.SourceKey);

    private static Task<int> CountCacheEventsAsync(VirtualEconomyIndexDbContext database) =>
        database.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS `Value` FROM cache_invalidation_events").SingleAsync();

    /// <summary>Every column of the catalogue tables, as text, for comparing two moments.</summary>
    private async Task<string> ReadAllRowsAsync()
    {
        await using var scope = await CreateScopeAsync();
        var database = scope.Database;
        var lines = new List<string>();
        lines.AddRange(await database.Database.SqlQueryRaw<string>(
            "SELECT CONCAT_WS('|', identifier, source_key, name, slug, item_class_identifier, IFNULL(category_identifier, ''), IFNULL(rarity_identifier, ''), IFNULL(image_source_url, ''), IFNULL(released_on, ''), status, IFNULL(default_variant_identifier, ''), IFNULL(CAST(attributes AS CHAR), ''), updated_at_utc, created_at_utc) AS `Value` FROM items ORDER BY identifier").ToListAsync());
        lines.AddRange(await database.Database.SqlQueryRaw<string>(
            "SELECT CONCAT_WS('|', identifier, item_identifier, IFNULL(market_hash_name, ''), slug, label, sort_order, status, IFNULL(CAST(attributes AS CHAR), '')) AS `Value` FROM item_variants ORDER BY identifier").ToListAsync());
        lines.AddRange(await database.Database.SqlQueryRaw<string>(
            "SELECT CONCAT_WS('|', identifier, IFNULL(parent_category_identifier, ''), IFNULL(item_class_identifier, ''), path, slug, name, item_count, sort_order) AS `Value` FROM item_categories ORDER BY identifier").ToListAsync());
        lines.AddRange(await database.Database.SqlQueryRaw<string>(
            "SELECT CONCAT_WS('|', identifier, rarity_key, name, colour_hex, sort_order) AS `Value` FROM rarities ORDER BY identifier").ToListAsync());
        lines.AddRange(await database.Database.SqlQueryRaw<string>(
            "SELECT CONCAT_WS('|', identifier, scope_key, slug, entity_type, entity_identifier, is_current) AS `Value` FROM slugs ORDER BY identifier").ToListAsync());
        lines.AddRange(await database.Database.SqlQueryRaw<string>(
            "SELECT CONCAT_WS('|', marketplace_identifier, external_item_identifier, variant_identifier) AS `Value` FROM marketplace_variant_mappings ORDER BY external_item_identifier").ToListAsync());
        return string.Join('\n', lines);
    }

    private sealed record StoredItem(
        int Identifier,
        string SourceKey,
        string Name,
        string Slug,
        string ClassKey,
        string? CategoryPath,
        string? RarityKey,
        string? ImageSourceUrl,
        string Status,
        int? DefaultVariantIdentifier);

    private sealed class TestScope(ServiceProvider provider, AsyncServiceScope scope) : IAsyncDisposable
    {
        public VirtualEconomyIndexDbContext Database => scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        public async ValueTask DisposeAsync()
        {
            await scope.DisposeAsync();
            await provider.DisposeAsync();
        }
    }
}

/// <summary>A connector folder that is never touched, for the registration test.</summary>
internal sealed class StubConnectorDataDirectory : IConnectorDataDirectory
{
    public string GetDirectory(string connectorName) => Path.GetTempPath();
}

/// <summary>A list the test sets, instead of the file.</summary>
internal sealed class FakePilotCardListSource(IReadOnlyList<PilotCard> cards) : IPilotCardListSource
{
    public IReadOnlyList<PilotCard> Cards { get; set; } = cards;

    public Task<IReadOnlyList<PilotCard>> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Cards);
}

/// <summary>
/// Loads the sample data again when <see cref="MagicTheGatheringCatalogueImportJobIntegrationTests"/> has finished, because its
/// tests fill the catalogue, and removes the <c>test-</c> game and its item class, which <see cref="DatabaseFixture.ResetAsync"/> keeps.
/// </summary>
public sealed class MagicTheGatheringDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (Fixture is null)
        {
            return;
        }

        await Fixture.ResetAsync();
        await using var provider = Fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        await database.Database.ExecuteSqlRawAsync(
            "DELETE FROM item_classes WHERE game_identifier IN (SELECT identifier FROM games WHERE slug LIKE 'test-%')");
        await database.Database.ExecuteSqlRawAsync("DELETE FROM games WHERE slug LIKE 'test-%'");
    }
}
