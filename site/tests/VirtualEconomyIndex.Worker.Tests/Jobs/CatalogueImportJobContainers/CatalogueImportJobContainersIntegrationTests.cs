using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.CatalogueImportJobContainers;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CatalogueImportJobContainersIntegrationTests : IClassFixture<CatalogueImportJobDatabaseReset>, IAsyncLifetime
{
    private static readonly string[] TableNames =
    [
        "container_rarity_odds", "container_contents", "containers", "collection_items", "collections", "game_update_entities",
        "game_updates", "item_variants", "items", "item_categories", "rarities", "slugs", "cache_invalidation_events",
    ];

    private readonly DatabaseFixture fixture;
    private readonly string temporaryDirectory = Path.Combine(Path.GetTempPath(), "vei-ing-021-" + Guid.NewGuid().ToString("N"));

    public CatalogueImportJobContainersIntegrationTests(DatabaseFixture fixture, CatalogueImportJobDatabaseReset reset)
    {
        this.fixture = fixture;
        reset.Fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(temporaryDirectory);
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        await database.Database.OpenConnectionAsync();
        await database.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 0");
        foreach (var tableName in TableNames)
        {
#pragma warning disable EF1002 // The table names are constants of this class.
            await database.Database.ExecuteSqlRawAsync($"TRUNCATE TABLE `{tableName}`");
#pragma warning restore EF1002
        }

        await database.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 1");
        await database.Database.CloseConnectionAsync();
    }

    public Task DisposeAsync()
    {
        Directory.Delete(temporaryDirectory, recursive: true);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task TheContentsAndOddsOfOneCaseAreImportedAndTheOddsComeFromTheFile()
    {
        var oddsFile = WriteOddsFile("""{ "version": 1, "sourceUrl": "https://odds.example.test/cases", "odds": { "MilSpec": 0.5, "Restricted": 0.3, "Classified": 0.15, "Covert": 0.04, "RareSpecial": 0.01 }, "statTrakProbability": 0.1 }""");

        var result = await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1"), oddsFile);

        Assert.Contains("containers: 2 added, 0 changed, 0 unchanged", result.Summary, StringComparison.Ordinal);
        Assert.Contains("collections: 1 added, 0 changed, 0 unchanged", result.Summary, StringComparison.Ordinal);
        await using var scope = await CreateScopeAsync();
        var database = scope.Database;
        var itemIdentifiers = await database.Set<Item>().AsNoTracking().Select(item => new { item.SourceKey, item.Identifier }).ToDictionaryAsync(item => item.SourceKey, item => item.Identifier);
        var firstCase = await database.Set<Container>().AsNoTracking().SingleAsync(container => container.ItemIdentifier == itemIdentifiers["test-crate-1"]);
        Assert.Equal(ContainerType.Case, firstCase.ContainerType);
        Assert.Equal(itemIdentifiers["test-key"], firstCase.KeyItemIdentifier);
        Assert.Equal(
            new CounterStrike2ContainerAttributes(0.1m, RequiresKey: true),
            GameAttributeSerializer.Deserialize<CounterStrike2ContainerAttributes>(firstCase.AttributesJson));
        var capsule = await database.Set<Container>().AsNoTracking().SingleAsync(container => container.ItemIdentifier == itemIdentifiers["test-capsule"]);
        Assert.Equal(ContainerType.Capsule, capsule.ContainerType);
        Assert.Null(capsule.KeyItemIdentifier);

        var contents = await database.Set<ContainerContent>().AsNoTracking()
            .Where(content => content.ContainerIdentifier == firstCase.Identifier)
            .ToDictionaryAsync(content => content.ItemIdentifier);
        Assert.Equal(5, contents.Count);
        Assert.True(contents[itemIdentifiers["test-skin-knife"]].IsSpecialItem);
        Assert.False(contents[itemIdentifiers["test-skin-0"]].IsSpecialItem);
        var rarityKeys = await database.Set<Rarity>().AsNoTracking().ToDictionaryAsync(rarity => rarity.Identifier, rarity => rarity.RarityKey);
        Assert.Equal("rarity_rare_weapon", rarityKeys[contents[itemIdentifiers["test-skin-0"]].RarityIdentifier!.Value]);
        Assert.Equal("rarity_rare_special", rarityKeys[contents[itemIdentifiers["test-skin-knife"]].RarityIdentifier!.Value]);

        var odds = await database.Set<ContainerRarityOdds>().AsNoTracking().ToListAsync();
        Assert.All(odds, row => Assert.Equal(firstCase.Identifier, row.ContainerIdentifier));
        Assert.All(odds, row => Assert.Equal("https://odds.example.test/cases", row.SourceUrl));
        var probabilities = odds.ToDictionary(row => rarityKeys[row.RarityIdentifier], row => row.Probability);
        Assert.Equal(
            new Dictionary<string, decimal>
            {
                ["rarity_rare_weapon"] = 0.5m,
                ["rarity_mythical_weapon"] = 0.3m,
                ["rarity_legendary_weapon"] = 0.15m,
                ["rarity_ancient_weapon"] = 0.04m,
                ["rarity_rare_special"] = 0.01m,
            },
            probabilities);

        Assert.Equal(1, await database.Set<Container>().CountAsync(container => container.Identifier == capsule.Identifier));
        Assert.Equal(1, await database.Set<ContainerContent>().CountAsync(content => content.ContainerIdentifier == capsule.Identifier));
    }

    [Fact]
    public async Task TheOddsOfTheShippedFileAddUpToOne()
    {
        var oddsFile = Path.Combine(FindRepositoryRoot(), "site", "src", "VirtualEconomyIndex.Ingestion", "Catalogue", "CounterStrike2", "ContainerRarityOdds.json");

        await RunToCompletionAsync(
            ContainerTestCatalogue.Build("test-hash-1"),
            oddsFile);

        await using var scope = await CreateScopeAsync();
        var odds = await scope.Database.Set<ContainerRarityOdds>().AsNoTracking().ToListAsync();
        Assert.Equal(5, odds.Count);
        Assert.InRange(odds.Sum(row => row.Probability), 0.9999m, 1.0001m);
        Assert.Equal(ContainerRarityOddsFile.Load(oddsFile).Odds.Values.Order(), odds.Select(row => row.Probability).Order());
    }

    [Fact]
    public async Task ARareSpecialItemOfAnOlderImportGetsTheRarityOfItsTier()
    {
        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1"), WriteDefaultOddsFile());
        await using (var before = await CreateScopeAsync())
        {
            var covert = await before.Database.Set<Rarity>().Where(rarity => rarity.RarityKey == "rarity_ancient_weapon").Select(rarity => (short?)rarity.Identifier).SingleAsync();
            Assert.Equal(1, await before.Database.Set<ContainerContent>().Where(content => content.IsSpecialItem)
                .ExecuteUpdateAsync(setters => setters.SetProperty(content => content.RarityIdentifier, covert)));
        }

        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-2"), WriteDefaultOddsFile());

        await using var scope = await CreateScopeAsync();
        var special = await scope.Database.Set<Rarity>().Where(rarity => rarity.RarityKey == "rarity_rare_special").Select(rarity => (short?)rarity.Identifier).SingleAsync();
        Assert.Equal(special, (await scope.Database.Set<ContainerContent>().AsNoTracking().SingleAsync(content => content.IsSpecialItem)).RarityIdentifier);
    }

    [Fact]
    public async Task TheFirstImportOfAnEmptyCatalogueCreatesNoGameUpdate()
    {
        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1", withSecondCollection: false), WriteDefaultOddsFile());

        await using var scope = await CreateScopeAsync();
        Assert.Equal(0, await scope.Database.Set<GameUpdate>().CountAsync());
        Assert.Equal(0, await scope.Database.Set<GameUpdateEntity>().CountAsync());
    }

    [Fact]
    public async Task ACaseAddedInALaterImportCreatesOneGameUpdateWithItsEntities()
    {
        var oddsFile = WriteDefaultOddsFile();
        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1"), oddsFile);

        var second = await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-2", withSecondCase: true), oddsFile);

        Assert.Contains("game_updates: 1 added, 0 changed, 0 unchanged", second.Summary, StringComparison.Ordinal);
        await using var scope = await CreateScopeAsync();
        var database = scope.Database;
        var update = await database.Set<GameUpdate>().AsNoTracking().SingleAsync();
        Assert.Equal("test-crate-2", update.SourceKey);
        Assert.Equal(GameUpdateSourceName.CatalogueImport, update.SourceName);
        Assert.Equal(GameUpdateType.ContainerRelease, update.UpdateType);
        Assert.Equal(GameUpdateStatus.Detected, update.Status);
        Assert.Equal("Test Case Two", update.Title);
        Assert.Equal("test-case-two", update.Slug);
        Assert.Equal(update.PublishedAtUtc, update.DetectedAtUtc);

        var container = await database.Set<Container>().AsNoTracking().SingleAsync(container => container.Item!.SourceKey == "test-crate-2");
        var itemIdentifiers = await database.Set<Item>().AsNoTracking().Select(item => new { item.SourceKey, item.Identifier }).ToDictionaryAsync(item => item.SourceKey, item => item.Identifier);
        var entities = await database.Set<GameUpdateEntity>().AsNoTracking()
            .Where(entity => entity.GameUpdateIdentifier == update.Identifier)
            .ToListAsync();
        Assert.Equal(3, entities.Count);
        Assert.Contains(entities, entity => entity.EntityType == GameUpdateEntityType.Container && entity.EntityIdentifier == container.Identifier);
        Assert.Contains(entities, entity => entity.EntityType == GameUpdateEntityType.Item && entity.EntityIdentifier == itemIdentifiers["test-skin-0"]);
        Assert.Contains(entities, entity => entity.EntityType == GameUpdateEntityType.Item && entity.EntityIdentifier == itemIdentifiers["test-skin-3"]);
        Assert.Equal(1, await database.Set<SlugRecord>().CountAsync(record => record.EntityType == "GameUpdate"));
    }

    [Fact]
    public async Task ACollectionAddedInALaterImportCreatesOneGameUpdateAndTheSecondSlugGetsASuffix()
    {
        var oddsFile = WriteDefaultOddsFile();
        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1"), oddsFile);

        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-2", withSecondCollection: true), oddsFile);

        await using var scope = await CreateScopeAsync();
        var database = scope.Database;
        var update = await database.Set<GameUpdate>().AsNoTracking().SingleAsync();
        Assert.Equal("test-collection-2", update.SourceKey);
        Assert.Equal(GameUpdateType.CollectionRelease, update.UpdateType);
        var slugs = await database.Set<Collection>().AsNoTracking().OrderBy(collection => collection.SourceKey).Select(collection => collection.Slug).ToListAsync();
        Assert.Equal(["test-collection", "test-collection-2"], slugs);
        var secondCollectionIdentifier = await database.Set<Collection>().Where(collection => collection.SourceKey == "test-collection-2").Select(collection => collection.Identifier).SingleAsync();
        var collectionItems = await database.Set<CollectionItem>().CountAsync(row => row.CollectionIdentifier == secondCollectionIdentifier);
        Assert.Equal(1, collectionItems);
        Assert.Equal(1 + 1, await database.Set<GameUpdateEntity>().CountAsync(entity => entity.GameUpdateIdentifier == update.Identifier));
    }

    [Fact]
    public async Task ASecondRunOfTheSameSnapshotAddsNothingAndChangesNoRow()
    {
        var oddsFile = WriteDefaultOddsFile();
        var snapshot = ContainerTestCatalogue.Build("test-hash-1");
        await RunToCompletionAsync(snapshot, oddsFile);
        var before = await ReadAllRowsAsync();

        var second = await RunToCompletionAsync(snapshot, oddsFile);

        Assert.Contains("containers: 0 added, 0 changed, 2 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Contains("collections: 0 added, 0 changed, 1 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Equal(0, second.ProcessedCount);
        Assert.Equal(before, await ReadAllRowsAsync());
    }

    [Fact]
    public async Task ARerunOfTheReleaseStepForTheSameContainerCreatesNoSecondGameUpdate()
    {
        var oddsFile = WriteDefaultOddsFile();
        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1"), oddsFile);
        var (containerIdentifier, itemIdentifier, gameIdentifier) = await ReadCaseAsync();
        var context = new CatalogueImportContext(gameIdentifier, false, fixture.TimeProvider.GetUtcNow().UtcDateTime);

        for (var run = 0; run < 2; run++)
        {
            var provider = fixture.CreateServiceProvider(services =>
            {
                services.AddCatalogueImportJob(CreateConfiguration(oddsFile, null));
                services.AddCatalogueContainerImport(CreateConfiguration(oddsFile, null));
            });
            await using var scope = provider.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<CatalogueContainerImportLog>().Add(
                new CatalogueReleaseCandidate(GameUpdateEntityType.Container, "test-crate-1", "Test Case One", containerIdentifier, [itemIdentifier]));
            var step = scope.ServiceProvider.GetServices<ICatalogueImportStep>().OfType<ReleaseDetectionStep>().Single();

            var counts = await step.ExecuteAsync(ContainerTestCatalogue.Build("test-hash-1"), context, CancellationToken.None);

            Assert.Equal(run == 0 ? 1 : 0, counts.Added);
            Assert.Equal(run == 0 ? 0 : 1, counts.Unchanged);
            await provider.DisposeAsync();
        }

        await using var check = await CreateScopeAsync();
        Assert.Equal(1, await check.Database.Set<GameUpdate>().CountAsync());
        Assert.Equal(2, await check.Database.Set<GameUpdateEntity>().CountAsync());
    }

    [Fact]
    public async Task AContentRowThatLeftTheSourceStaysAndNoDuplicateIsAdded()
    {
        var oddsFile = WriteDefaultOddsFile();
        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1"), oddsFile);

        await RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-2", withoutKnifeInFirstCase: true), oddsFile);

        await using var scope = await CreateScopeAsync();
        var firstCase = await scope.Database.Set<Container>().AsNoTracking().SingleAsync(container => container.Item!.SourceKey == "test-crate-1");
        Assert.Equal(5, await scope.Database.Set<ContainerContent>().CountAsync(content => content.ContainerIdentifier == firstCase.Identifier));
    }

    [Fact]
    public async Task ASkinListedTwiceUnderOneNameTakesTheItemThatHasThePricesAlsoInRowsOfAnOlderImport()
    {
        var oddsFile = WriteDefaultOddsFile();
        var catalogue = ContainerTestCatalogue.WithTwinOfTheFirstSkin("test-hash-1");
        await RunToCompletionAsync(catalogue, oddsFile);

        await using (var scope = await CreateScopeAsync())
        {
            await AssertTheTwinIsReplacedAsync(scope.Database);

            // What an import before this rule left behind.
            await scope.Database.Database.ExecuteSqlRawAsync(
                "UPDATE container_contents SET item_identifier = (SELECT identifier FROM items WHERE source_key = 'test-skin-twin') WHERE item_identifier = (SELECT identifier FROM items WHERE source_key = 'test-skin-0')");
            await scope.Database.Database.ExecuteSqlRawAsync(
                "UPDATE collection_items SET item_identifier = (SELECT identifier FROM items WHERE source_key = 'test-skin-twin') WHERE item_identifier = (SELECT identifier FROM items WHERE source_key = 'test-skin-0')");
        }

        await RunToCompletionAsync(catalogue with { ContentHash = "test-hash-2" }, oddsFile);

        await using var check = await CreateScopeAsync();
        await AssertTheTwinIsReplacedAsync(check.Database);
    }

    private static async Task AssertTheTwinIsReplacedAsync(VirtualEconomyIndexDbContext database)
    {
        var contents = await database.Set<ContainerContent>().AsNoTracking()
            .Where(content => database.Set<Container>().Any(container => container.Identifier == content.ContainerIdentifier && container.Item!.SourceKey == "test-crate-1"))
            .Select(content => content.Item!.SourceKey)
            .ToListAsync();
        var collection = await database.Set<CollectionItem>().AsNoTracking().Select(row => row.Item!.SourceKey).ToListAsync();
        Assert.Equal(5, contents.Count);
        Assert.Contains("test-skin-0", contents);
        Assert.DoesNotContain("test-skin-twin", contents);
        Assert.Equal(3, collection.Count);
        Assert.Contains("test-skin-0", collection);
        Assert.DoesNotContain("test-skin-twin", collection);
    }

    [Fact]
    public async Task ACaseWithoutAnOddsFileFailsWithAMessageThatNamesTheKey()
    {
        var missing = Path.Combine(temporaryDirectory, "missing.json");

        var exception = await Assert.ThrowsAsync<CatalogueImportException>(() => RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1"), missing));

        Assert.Contains("OddsFilePath", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OddsThatDoNotAddUpToOneAreRejectedAndNoContainerIsWritten()
    {
        var oddsFile = WriteOddsFile("""{ "version": 1, "sourceUrl": "", "odds": { "MilSpec": 0.5, "Restricted": 0.3 }, "statTrakProbability": 0.1 }""");

        var exception = await Assert.ThrowsAsync<CatalogueImportException>(() => RunToCompletionAsync(ContainerTestCatalogue.Build("test-hash-1"), oddsFile));

        Assert.Contains("add up to", exception.Message, StringComparison.Ordinal);
        await using var scope = await CreateScopeAsync();
        Assert.Equal(0, await scope.Database.Set<Container>().CountAsync());
        Assert.Equal(0, await scope.Database.Set<ContainerRarityOdds>().CountAsync());
    }

    [Fact]
    public void TheModuleRegistersTheThreeStepsAfterTheFourStepsOfTheJob()
    {
        using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<ICounterStrike2CatalogueSource>(new FakeCatalogueSource(ContainerTestCatalogue.Build("test-hash-1")));
            services.AddCatalogueImportJob(CreateConfiguration(null, null));
            services.AddCatalogueContainerImport(CreateConfiguration(null, null));
            services.AddCatalogueContainerImport(CreateConfiguration(null, null));
        });
        using var scope = provider.CreateScope();

        Assert.Equal([100, 200, 300, 400, 500, 600, 700], scope.ServiceProvider.GetServices<ICatalogueImportStep>().Select(step => step.Order).Order());
        Assert.Single(scope.ServiceProvider.GetServices<IBackgroundJob>(), job => job.Name == "CatalogueImportJob");
    }

    private string WriteDefaultOddsFile() =>
        WriteOddsFile("""{ "version": 1, "sourceUrl": "", "odds": { "MilSpec": 0.7992, "Restricted": 0.1598, "Classified": 0.0320, "Covert": 0.0064, "RareSpecial": 0.0026 }, "statTrakProbability": 0.1 }""");

    private string WriteOddsFile(string json)
    {
        var path = Path.Combine(temporaryDirectory, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, json);
        return path;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CLAUDE.md")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    private static IConfiguration CreateConfiguration(string? oddsFilePath, IReadOnlyDictionary<string, string?>? overrides)
    {
        var values = new Dictionary<string, string?>
        {
            ["Connectors:ByMykelCatalogue:MaximumShrinkPercent"] = "2",
        };
        if (oddsFilePath is not null)
        {
            values["CatalogueImport:Containers:OddsFilePath"] = oddsFilePath;
        }

        foreach (var (key, value) in overrides ?? new Dictionary<string, string?>())
        {
            values[key] = value;
        }

        return new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.CatalogueImportJob.json"), optional: false)
            .AddInMemoryCollection(values)
            .Build();
    }

    /// <summary>Calls the job, passing back its saved state, until it completes; returns the last result.</summary>
    private async Task<JobStepResult> RunToCompletionAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        string oddsFilePath,
        IReadOnlyDictionary<string, string?>? overrides = null)
    {
        var configuration = CreateConfiguration(oddsFilePath, overrides);
        var source = new FakeCatalogueSource(snapshot);
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<ICounterStrike2CatalogueSource>(source);
            services.AddCatalogueImportJob(configuration);
            services.AddCatalogueContainerImport(configuration);
        });

        string? savedState = null;
        for (var call = 0; call < 50; call++)
        {
            await using var scope = provider.CreateAsyncScope();
            var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(job => job.Name == "CatalogueImportJob");
            var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
            var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddMinutes(10), now, null, savedState), CancellationToken.None);
            if (result.IsComplete)
            {
                return result;
            }

            savedState = result.SavedState;
        }

        throw new InvalidOperationException("The job did not complete in 50 calls.");
    }

    private async Task<(int ContainerIdentifier, int ItemIdentifier, short GameIdentifier)> ReadCaseAsync()
    {
        await using var scope = await CreateScopeAsync();
        var container = await scope.Database.Set<Container>().AsNoTracking()
            .Where(entry => entry.Item!.SourceKey == "test-crate-1")
            .Select(entry => new { entry.Identifier, entry.Item!.GameIdentifier })
            .SingleAsync();
        var itemIdentifier = await scope.Database.Set<Item>().AsNoTracking().Where(item => item.SourceKey == "test-skin-0").Select(item => item.Identifier).SingleAsync();
        return (container.Identifier, itemIdentifier, container.GameIdentifier);
    }

    private async Task<TestScope> CreateScopeAsync()
    {
        var provider = fixture.CreateServiceProvider(_ => { });
        var scope = provider.CreateAsyncScope();
        await Task.CompletedTask;
        return new TestScope(provider, scope);
    }

    /// <summary>Every column of the container, collection, update and slug tables, as text, for comparing two moments.</summary>
    private async Task<string> ReadAllRowsAsync()
    {
        await using var scope = await CreateScopeAsync();
        var database = scope.Database;
        string[] queries =
        [
            "SELECT CONCAT_WS('|', identifier, item_identifier, container_type, IFNULL(key_item_identifier, ''), IFNULL(CAST(attributes AS CHAR), ''), created_at_utc) AS `Value` FROM containers ORDER BY identifier",
            "SELECT CONCAT_WS('|', container_identifier, item_identifier, IFNULL(rarity_identifier, ''), is_special_item, IFNULL(drop_probability, '')) AS `Value` FROM container_contents ORDER BY container_identifier, item_identifier",
            "SELECT CONCAT_WS('|', container_identifier, rarity_identifier, probability, source_url) AS `Value` FROM container_rarity_odds ORDER BY container_identifier, rarity_identifier",
            "SELECT CONCAT_WS('|', identifier, source_key, name, slug, IFNULL(image_source_url, ''), IFNULL(released_on, ''), created_at_utc) AS `Value` FROM collections ORDER BY identifier",
            "SELECT CONCAT_WS('|', collection_identifier, item_identifier) AS `Value` FROM collection_items ORDER BY collection_identifier, item_identifier",
            "SELECT CONCAT_WS('|', identifier, source_key, title, slug, update_type, status, published_at_utc, detected_at_utc) AS `Value` FROM game_updates ORDER BY identifier",
            "SELECT CONCAT_WS('|', game_update_identifier, entity_type, entity_identifier) AS `Value` FROM game_update_entities ORDER BY game_update_identifier, entity_type, entity_identifier",
            "SELECT CONCAT_WS('|', identifier, scope_key, slug, entity_type, entity_identifier, is_current) AS `Value` FROM slugs ORDER BY identifier",
        ];
        var lines = new List<string>();
        foreach (var query in queries)
        {
#pragma warning disable EF1002 // The statements are constants of this method.
            lines.AddRange(await database.Database.SqlQueryRaw<string>(query).ToListAsync());
#pragma warning restore EF1002
        }

        return string.Join('\n', lines);
    }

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
