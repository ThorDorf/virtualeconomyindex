using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Jobs.SingleSourceGameEligibility;
using Job = VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling.ConnectorPollingJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// A snapshot prepared in steps (decision DATA-9) end to end against the sample database, with the real matcher, writer and
/// health recorder: <see cref="SteppedSnapshotTestConnector"/> stages the fixture <c>Fixtures/stepped-snapshot-2026-12-19.jsonl</c>
/// two lines per step. The marketplace of the test lists six variants of the sample data; the fixture holds five of them.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ConnectorPollingJobSteppedSnapshotIntegrationTests : IClassFixture<ConnectorPollingJobDatabaseReset>, IAsyncLifetime
{
    private const int LinesPerStep = 2;
    private const string LeftOutMarketHashName = "Kilowatt Case Key";
    private static readonly DateTime PollUtc = DatabaseFixture.SampleNowUtc.AddHours(2);

    private static readonly string[] FileMarketHashNames =
    [
        "Kilowatt Case",
        "Operation Phoenix Weapon Case",
        "Recoil Case",
        "Sir Bloody Miami Darryl | The Professionals",
        "Special Agent Ava | FBI",
    ];

    private readonly DatabaseFixture fixture;
    private readonly string suffix = Guid.NewGuid().ToString("N")[..12];
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(PollUtc));
    private readonly string temporaryDirectory = Path.Combine(Path.GetTempPath(), "stepped-snapshot-" + Guid.NewGuid().ToString("N"));
    private short marketplaceIdentifier;
    private int leftOutVariantIdentifier;

    public ConnectorPollingJobSteppedSnapshotIntegrationTests(DatabaseFixture fixture, ConnectorPollingJobDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    private string ConnectorName => "Stepped" + suffix;

    public async Task InitializeAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var marketplace = new Marketplace
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            ConnectorName = ConnectorName,
            Slug = "stepped-" + suffix,
            Name = "Stepped " + suffix,
            WebsiteUrl = "https://example.test/",
            MarketplaceType = MarketplaceType.PeerToPeer,
            QuoteCurrencyIdentifier = 1,
            PermissionStatus = PermissionStatus.NotAsked,
        };
        context.Add(marketplace);
        await context.SaveChangesAsync();
        marketplaceIdentifier = marketplace.Identifier;

        string[] listedNames = [.. FileMarketHashNames, LeftOutMarketHashName];
        var variants = await context.Set<ItemVariant>()
            .AsNoTracking()
            .Where(variant => variant.GameIdentifier == 1 && variant.MarketHashName != null && listedNames.Contains(variant.MarketHashName))
            .Select(variant => new { variant.Identifier, variant.MarketHashName })
            .ToListAsync();
        Assert.Equal(listedNames.Order(StringComparer.Ordinal), variants.Select(variant => variant.MarketHashName!).Order(StringComparer.Ordinal));
        leftOutVariantIdentifier = variants.Single(variant => variant.MarketHashName == LeftOutMarketHashName).Identifier;

        // The marketplace lists all six at a price the fixture changes.
        foreach (var variant in variants)
        {
            context.Add(new MarketplaceListingSummary
            {
                VariantIdentifier = variant.Identifier,
                MarketplaceIdentifier = marketplaceIdentifier,
                LowestPrice = 1.00m,
                Quantity = 5,
                LastChangedAtUtc = DatabaseFixture.SampleNowUtc,
                LastSeenAtUtc = DatabaseFixture.SampleNowUtc,
            });
        }

        await context.SaveChangesAsync();
    }

    public Task DisposeAsync()
    {
        if (Directory.Exists(temporaryDirectory))
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }

        return Task.CompletedTask;
    }

    [Fact]
    public async Task Nothing_is_written_while_the_snapshot_is_in_preparation_and_the_ready_step_applies_it_with_one_delisting()
    {
        var connector = new SteppedSnapshotTestConnector(ConnectorName, FixturePath(), CreateDataDirectory(), LinesPerStep);
        var summariesBefore = await ReadSummariesAsync();

        // Five lines, two per step: two steps in preparation, then the step that stages the last line applies the snapshot.
        for (var step = 1; step <= 2; step++)
        {
            var result = await RunAsync(connector);

            Assert.False(result.IsComplete);
            Assert.StartsWith(Job.SnapshotInPreparationSummaryPrefix, result.Summary, StringComparison.Ordinal);
            Assert.Equal(5 - (step * LinesPerStep), result.RemainingCount);
            Assert.Equal(0, connector.FetchCallCount);
            Assert.Equal(0, await CountObservationsAsync());
            Assert.Equal(0, await CountDelistingsAsync());
            Assert.Equal(summariesBefore, await ReadSummariesAsync());
            var health = await ReadHealthAsync();
            Assert.Equal((step * LinesPerStep).ToString(CultureInfo.InvariantCulture), health.ResumeCursor);
            Assert.Null(health.LastSuccessAtUtc);
            Assert.Equal(0, health.ConsecutiveFailureCount);
        }

        var ready = await RunAsync(connector);

        Assert.True(ready.IsComplete);
        Assert.Contains("matched=5 unmatched=0 invalid=0 changed=5", ready.Summary, StringComparison.Ordinal);
        Assert.Contains("delisted=1", ready.Summary, StringComparison.Ordinal);
        Assert.Equal(1, connector.FetchCallCount);
        Assert.Equal(6, await CountObservationsAsync());
        Assert.Equal(1, await CountDelistingsAsync());
        Assert.Equal(1, await CountDelistingsAsync(leftOutVariantIdentifier));
        Assert.NotEqual(summariesBefore, await ReadSummariesAsync());
        var healthAfter = await ReadHealthAsync();
        Assert.Equal(PollUtc, healthAfter.LastSuccessAtUtc);
        Assert.Equal("5", healthAfter.ResumeCursor);

        // A second complete run with the same file changes no row (rule 13 b): the source is unchanged, so it is ready at once.
        var observationsAfterFirstRun = await CountObservationsAsync();
        var summariesAfterFirstRun = await ReadSummariesAsync();

        var second = await RunAsync(connector);

        Assert.True(second.IsComplete);
        Assert.Contains("changed=0", second.Summary, StringComparison.Ordinal);
        Assert.Contains("delisted=0", second.Summary, StringComparison.Ordinal);
        Assert.Equal(observationsAfterFirstRun, await CountObservationsAsync());
        Assert.Equal(1, await CountDelistingsAsync());
        Assert.Equal(summariesAfterFirstRun, await ReadSummariesAsync());
        Assert.Equal(4, connector.PreparationCallCount);
    }

    /// <summary>
    /// A connector of another game (<c>Connectors:&lt;Name&gt;:GameSlug</c>, here <see cref="SecondGame"/>) returns names of Counter-Strike 2
    /// items: they never reach the Counter-Strike 2 variants, and the snapshot is prepared although the game has no variant yet.
    /// </summary>
    [Fact]
    public async Task A_connector_of_another_game_never_writes_to_a_variant_of_the_default_game()
    {
        await SecondGame.AddAsync(fixture);
        try
        {
            var connector = new SteppedSnapshotTestConnector(ConnectorName, FixturePath(), CreateDataDirectory(), linesPerStep: 5);

            var beforeTheImport = await RunAsync(connector, SecondGame.Slug);

            Assert.True(beforeTheImport.IsComplete);
            Assert.Equal(Job.NoVariantsSummaryPrefix + " " + SecondGame.Slug, beforeTheImport.Summary);
            Assert.Equal(0, connector.FetchCallCount);
            Assert.Equal("5", (await ReadHealthAsync()).ResumeCursor);

            await AddMappedCardAsync();
            var afterTheImport = await RunAsync(connector, SecondGame.Slug);

            Assert.Contains("matched=0 unmatched=5", afterTheImport.Summary, StringComparison.Ordinal);
            Assert.Equal(1, connector.FetchCallCount);

            // The six variants the set-up lists at this marketplace belong to the default game: the complete snapshot of another game leaves them listed.
            Assert.Equal(0, await CountDelistingsAsync());
            Assert.Equal(0, await CountObservationsAsync());
        }
        finally
        {
            await fixture.ResetAsync();
            await SecondGame.RemoveAsync(fixture);
        }
    }

    private async Task AddMappedCardAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var game = await context.Set<Game>().SingleAsync(candidate => candidate.Slug == SecondGame.Slug);
        var itemClass = await context.Set<ItemClass>().SingleAsync(candidate => candidate.GameIdentifier == game.Identifier);
        var item = new Item
        {
            GameIdentifier = game.Identifier,
            ItemClassIdentifier = itemClass.Identifier,
            SourceKey = "card-" + suffix,
            Name = "Card " + suffix,
            Slug = "card-" + suffix,
            Status = ItemStatus.Active,
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            UpdatedAtUtc = DatabaseFixture.SampleNowUtc,
        };
        var variant = new ItemVariant
        {
            GameIdentifier = game.Identifier,
            Slug = "standard",
            Label = "Standard",
            Status = ItemStatus.Active,
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
        };
        item.Variants.Add(variant);
        context.Add(item);
        await context.SaveChangesAsync();
        context.Add(new MarketplaceVariantMapping
        {
            MarketplaceIdentifier = marketplaceIdentifier,
            ExternalItemIdentifier = "card-" + suffix,
            VariantIdentifier = variant.Identifier,
        });
        await context.SaveChangesAsync();
    }

    private static string FixturePath([CallerFilePath] string sourceFilePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourceFilePath)!, "Fixtures", "stepped-snapshot-2026-12-19.jsonl");

    private IConnectorDataDirectory CreateDataDirectory()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:ConnectorDataDirectory"] = temporaryDirectory })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { ContentRootPath = temporaryDirectory });
        services.AddConnectorSnapshots(configuration);
        return services.BuildServiceProvider().GetRequiredService<IConnectorDataDirectory>();
    }

    private async Task<JobStepResult> RunAsync(SteppedSnapshotTestConnector connector, string? gameSlug = null)
    {
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddPriceObservationWriter(fixture.SampleConfiguration);
            services.AddMarketplaceListingSummaryWriter(fixture.SampleConfiguration);
            services.AddObservationChangeWriter(fixture.SampleConfiguration);
            services.AddVariantMatching(fixture.SampleConfiguration);
            services.AddConnectorHealthRecorder(fixture.SampleConfiguration);
            services.AddConnectorPollingJob(fixture.SampleConfiguration);
            services.AddSingleton<IMarketplaceConnector>(connector);
            services.Configure<ConnectorOptions>(connector.ConnectorName, options =>
            {
                options.Enabled = true;
                options.GameSlug = gameSlug;
                options.BaseAddress = "https://example.test/";
                options.PollingIntervalSeconds = 300;
            });
        });
        await using var scope = provider.CreateAsyncScope();
        var job = Assert.Single(scope.ServiceProvider.GetRequiredService<ConnectorPollingJobSource>().CreateJobs());

        var now = clock.GetUtcNow().UtcDateTime;
        return await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);
    }

    private async Task<int> CountObservationsAsync() =>
        await CountAsync("SELECT COUNT(*) FROM price_observations WHERE marketplace_identifier = @marketplace", null);

    private async Task<int> CountDelistingsAsync(int? variantIdentifier = null) =>
        await CountAsync(
            "SELECT COUNT(*) FROM price_observations WHERE marketplace_identifier = @marketplace AND price IS NULL AND quantity = 0"
            + (variantIdentifier is null ? string.Empty : " AND variant_identifier = @variant"),
            variantIdentifier);

    private async Task<int> CountAsync(string commandText, int? variantIdentifier)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statements are constants of this class.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        command.Parameters.AddWithValue("@variant", variantIdentifier);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private async Task<string> ReadSummariesAsync()
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT variant_identifier, lowest_price, quantity, last_changed_at_utc, last_seen_at_utc FROM marketplace_listing_summaries "
            + "WHERE marketplace_identifier = @marketplace ORDER BY variant_identifier",
            connection);
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add(string.Join(
                "|",
                Enumerable.Range(0, reader.FieldCount).Select(ordinal => Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture))));
        }

        return string.Join(";", rows);
    }

    private async Task<HealthRow> ReadHealthAsync()
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT last_success_at_utc, consecutive_failure_count, resume_cursor FROM connector_health WHERE connector_name = @name",
            connection);
        command.Parameters.AddWithValue("@name", ConnectorName);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "No connector_health row was written.");
        return new HealthRow(
            reader.IsDBNull(0) ? null : DateTime.SpecifyKind(reader.GetDateTime(0), DateTimeKind.Utc),
            reader.GetInt32(1),
            reader.IsDBNull(2) ? null : reader.GetString(2));
    }

    private sealed record HealthRow(DateTime? LastSuccessAtUtc, int ConsecutiveFailureCount, string? ResumeCursor);
}
