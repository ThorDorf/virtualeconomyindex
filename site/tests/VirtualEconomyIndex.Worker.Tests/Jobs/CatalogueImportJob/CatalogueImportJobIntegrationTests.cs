using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.CatalogueImportJob;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CatalogueImportJobIntegrationTests : IClassFixture<CatalogueImportJobDatabaseReset>, IAsyncLifetime
{
    private static readonly string[] CatalogueTableNames =
        ["item_variants", "items", "item_categories", "rarities", "slugs", "cache_invalidation_events"];

    private readonly DatabaseFixture fixture;

    public CatalogueImportJobIntegrationTests(DatabaseFixture fixture, CatalogueImportJobDatabaseReset reset)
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
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task TheFirstImportCreatesRaritiesCategoriesItemsVariantsAndSlugs()
    {
        var result = await RunToCompletionAsync(new FakeCatalogueSource(TestCatalogue.Standard()));

        Assert.True(result.IsComplete);
        Assert.Contains("items: 7 added, 0 changed, 0 unchanged", result.Summary, StringComparison.Ordinal);
        Assert.Contains("item_variants: 11 added", result.Summary, StringComparison.Ordinal);

        await using var scope = await CreateScopeAsync();
        var database = scope.Database;
        var items = await ReadItemsAsync(database);
        Assert.Equal("ak-47-redline", items["test-skin-redline"].Slug);
        Assert.Equal("karambit-fade", items["test-skin-karambit"].Slug);
        Assert.Equal("Knife", items["test-skin-karambit"].ClassKey);
        Assert.Equal("Gloves", items["test-skin-gloves"].ClassKey);
        Assert.Equal("Container", items["test-crate"].ClassKey);
        Assert.Null(items["test-crate"].CategoryPath);
        Assert.Equal("rifles/ak-47", items["test-skin-redline"].CategoryPath);
        Assert.Equal(2020, items["test-crate"].ReleasedOnYear);
        Assert.Equal("Active", items["test-crate"].Status);

        var redlineVariants = await database.Set<ItemVariant>().AsNoTracking()
            .Where(variant => variant.ItemIdentifier == items["test-skin-redline"].Identifier)
            .OrderBy(variant => variant.SortOrder)
            .ToListAsync();
        Assert.Equal(["factory-new", "field-tested", "stattrak-field-tested", "souvenir-minimal-wear"], redlineVariants.Select(variant => variant.Slug));
        Assert.Equal(redlineVariants[1].Identifier, items["test-skin-redline"].DefaultVariantIdentifier);

        var karambitDefault = await database.Set<ItemVariant>().AsNoTracking()
            .SingleAsync(variant => variant.Identifier == items["test-skin-karambit"].DefaultVariantIdentifier);
        Assert.Equal("factory-new", karambitDefault.Slug);

        var categories = await database.Set<ItemCategory>().AsNoTracking().ToDictionaryAsync(category => category.Path);
        Assert.Equal(
            ["agents", "gloves", "gloves/sport-gloves", "knives", "knives/karambit", "rifles", "rifles/ak-47", "stickers"],
            categories.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(1, categories["rifles"].ItemCount);
        Assert.Equal(1, categories["rifles/ak-47"].ItemCount);
        Assert.Equal(2, categories["stickers"].ItemCount);

        Assert.Equal(3, await database.Set<Rarity>().CountAsync());
        Assert.Equal("#d32ce6", (await database.Set<Rarity>().SingleAsync(rarity => rarity.RarityKey == "rarity_legendary_weapon")).ColourHex);

        Assert.Equal(7, await database.Set<SlugRecord>().CountAsync(record => record.EntityType == "Item"));
        Assert.Equal(11, await database.Set<SlugRecord>().CountAsync(record => record.EntityType == "ItemVariant"));
        Assert.Equal(8, await database.Set<SlugRecord>().CountAsync(record => record.EntityType == "ItemCategory"));
        Assert.Equal(1, await CountCacheEventsAsync(database));
    }

    [Fact]
    public async Task ASecondImportOfTheSameSnapshotReportsOnlyUnchangedAndChangesNoRow()
    {
        var source = new FakeCatalogueSource(TestCatalogue.Standard());
        await RunToCompletionAsync(source);
        var before = await ReadAllRowsAsync();

        var second = await RunToCompletionAsync(source);

        Assert.Contains("rarities: 0 added, 0 changed, 3 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Contains("item_categories: 0 added, 0 changed, 8 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Contains("items: 0 added, 0 changed, 7 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Contains("item_variants: 0 added, 0 changed, 11 unchanged", second.Summary, StringComparison.Ordinal);
        Assert.Equal(0, second.ProcessedCount);
        Assert.Equal(before, await ReadAllRowsAsync());
        await using var scope = await CreateScopeAsync();
        Assert.Equal(1, await CountCacheEventsAsync(scope.Database));
    }

    [Fact]
    public async Task AnImportCutIntoManyStepsGivesTheSameRows()
    {
        var source = new FakeCatalogueSource(TestCatalogue.Standard());

        var steps = await RunToCompletionAsync(source, deadlineInThePast: true, batchSize: 2);

        Assert.True(steps.IsComplete);
        Assert.Equal(1, source.CallCount);
        Assert.Contains("items: 7 added, 0 changed, 0 unchanged", steps.Summary, StringComparison.Ordinal);
        Assert.Contains("item_variants: 11 added, 0 changed, 0 unchanged", steps.Summary, StringComparison.Ordinal);
        var second = await RunToCompletionAsync(source);
        Assert.Contains("items: 0 added, 0 changed, 7 unchanged", second.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARenamedItemKeepsItsSlug()
    {
        var source = new FakeCatalogueSource(TestCatalogue.Standard());
        await RunToCompletionAsync(source);

        source.Snapshot = TestCatalogue.Standard(redlineName: "AK-47 | Redline Renamed", contentHash: "test-hash-2");
        var second = await RunToCompletionAsync(source);

        Assert.Contains("items: 0 added, 1 changed, 6 unchanged", second.Summary, StringComparison.Ordinal);
        await using var scope = await CreateScopeAsync();
        var item = (await ReadItemsAsync(scope.Database))["test-skin-redline"];
        Assert.Equal("AK-47 | Redline Renamed", item.Name);
        Assert.Equal("ak-47-redline", item.Slug);
    }

    [Fact]
    public async Task AnItemMissingFromTheSnapshotStays()
    {
        var source = new FakeCatalogueSource(TestCatalogue.Standard());
        await RunToCompletionAsync(source);

        source.Snapshot = TestCatalogue.Standard(withSecondSticker: false, contentHash: "test-hash-2");
        var second = await RunToCompletionAsync(source);

        Assert.Contains("items: 0 added, 0 changed, 6 unchanged", second.Summary, StringComparison.Ordinal);
        await using var scope = await CreateScopeAsync();
        var items = await ReadItemsAsync(scope.Database);
        Assert.Equal("sticker-test-team-2", items["test-sticker-b"].Slug);
        Assert.Equal("Active", items["test-sticker-b"].Status);
    }

    [Fact]
    public async Task TwoItemsWithTheSameNameGetTwoOnTheSecondSlug()
    {
        await RunToCompletionAsync(new FakeCatalogueSource(TestCatalogue.Standard()));

        await using var scope = await CreateScopeAsync();
        var items = await ReadItemsAsync(scope.Database);
        Assert.Equal("sticker-test-team", items["test-sticker-a"].Slug);
        Assert.Equal("sticker-test-team-2", items["test-sticker-b"].Slug);
    }

    [Fact]
    public async Task AVariantWithoutAMarketHashNameIsStored()
    {
        await RunToCompletionAsync(new FakeCatalogueSource(TestCatalogue.Standard()));

        await using var scope = await CreateScopeAsync();
        var agent = (await ReadItemsAsync(scope.Database))["test-agent"];
        var variant = await scope.Database.Set<ItemVariant>().AsNoTracking().SingleAsync(variant => variant.ItemIdentifier == agent.Identifier);
        Assert.Null(variant.MarketHashName);
        Assert.Equal("standard", variant.Slug);
        Assert.Equal(variant.Identifier, agent.DefaultVariantIdentifier);
    }

    [Fact]
    public async Task AThreePercentShrinkAbortsAndLeavesTheTablesUntouched()
    {
        var source = new FakeCatalogueSource(TestCatalogue.ManySkins(100, "test-hash-100"));
        await RunToCompletionAsync(source);
        var before = await ReadAllRowsAsync();

        source.Snapshot = TestCatalogue.ManySkins(97, "test-hash-97");
        await Assert.ThrowsAsync<CatalogueShrinkException>(() => RunToCompletionAsync(source));

        Assert.Equal(before, await ReadAllRowsAsync());
    }

    [Fact]
    public async Task ATwoPercentShrinkIsImported()
    {
        var source = new FakeCatalogueSource(TestCatalogue.ManySkins(100, "test-hash-100"));
        await RunToCompletionAsync(source);

        source.Snapshot = TestCatalogue.ManySkins(98, "test-hash-98");
        var result = await RunToCompletionAsync(source);

        Assert.Contains("items: 0 added, 0 changed, 98 unchanged", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void TheModuleRegistersTheJobAndItsFourSteps()
    {
        using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<ICounterStrike2CatalogueSource>(new FakeCatalogueSource(TestCatalogue.Standard()));
            services.AddCatalogueImportJob(CreateConfiguration(null));
        });
        using var scope = provider.CreateScope();

        Assert.Contains(scope.ServiceProvider.GetServices<IBackgroundJob>(), job => job.Name == "CatalogueImportJob");
        Assert.Equal([100, 200, 300, 400], scope.ServiceProvider.GetServices<ICatalogueImportStep>().Select(step => step.Order).Order());
    }

    [Fact]
    public void TheFragmentSetsTheScheduleAndTheGame()
    {
        var configuration = CreateConfiguration(null);

        Assert.Equal("true", configuration["Jobs:CatalogueImportJob:Enabled"], ignoreCase: true);
        Assert.Equal("21600", configuration["Jobs:CatalogueImportJob:IntervalSeconds"]);
        Assert.Null(configuration["Jobs:CatalogueImportJob:DailyAtUtc"]);
        Assert.Equal("true", configuration["Jobs:CatalogueImportJob:RunAtStartup"], ignoreCase: true);
        Assert.Equal("cs2", configuration["CatalogueImport:GameSlug"]);
    }

    private static IConfiguration CreateConfiguration(int? batchSize)
    {
        var overrides = new Dictionary<string, string?>
        {
            ["Connectors:ByMykelCatalogue:MaximumShrinkPercent"] = "2",
        };
        if (batchSize is not null)
        {
            overrides["CatalogueImport:BatchSize"] = batchSize.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.CatalogueImportJob.json"), optional: false)
            .AddInMemoryCollection(overrides)
            .Build();
    }

    /// <summary>Calls the job, passing back its saved state, until it completes; returns the last result.</summary>
    private async Task<JobStepResult> RunToCompletionAsync(FakeCatalogueSource source, bool deadlineInThePast = false, int? batchSize = null)
    {
        var configuration = CreateConfiguration(batchSize);
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<ICounterStrike2CatalogueSource>(source);
            services.AddCatalogueImportJob(configuration);
        });

        string? savedState = null;
        for (var call = 0; call < 200; call++)
        {
            await using var scope = provider.CreateAsyncScope();
            var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(job => job.Name == "CatalogueImportJob");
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
                item.ReleasedOn.HasValue ? item.ReleasedOn.Value.Year : null,
                item.Status.ToString(),
                item.DefaultVariantIdentifier))
            .ToDictionaryAsync(item => item.SourceKey);

    private static Task<int> CountCacheEventsAsync(VirtualEconomyIndexDbContext database) =>
        database.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS `Value` FROM cache_invalidation_events").SingleAsync();

    /// <summary>Every column of the four catalogue tables and of <c>slugs</c>, as text, for comparing two moments.</summary>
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
        return string.Join('\n', lines);
    }

    private sealed record StoredItem(
        int Identifier,
        string SourceKey,
        string Name,
        string Slug,
        string ClassKey,
        string? CategoryPath,
        int? ReleasedOnYear,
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

/// <summary>Loads the sample data again when <see cref="CatalogueImportJobIntegrationTests"/> has finished, because its tests empty the catalogue.</summary>
public sealed class CatalogueImportJobDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
