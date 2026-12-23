using System.Globalization;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;
using VirtualEconomyIndex.Worker.Scheduling;
using static VirtualEconomyIndex.Worker.Tests.Jobs.IndexNowSubmissionJob.IndexNowSubmissionTestSupport;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob.IndexNowSubmissionJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexNowSubmissionJob;

/// <summary>ING-043 rule 13 integration test: the job and its SQL against MySQL 8.4 with the sample data set anchored at 2027-01-01 12:00.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexNowSubmissionJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task TheSecondRunChangesNoRowAndOnlyChangedIndexableOrReleasedNoIndexPagesAreMarked()
    {
        await ExecuteAsync("UPDATE page_index_states SET index_now_submitted_at_utc = NULL, content_changed_at_utc = '2026-12-20 00:00:00', released_at_utc = NULL");
        await ExecuteAsync("UPDATE page_index_states SET released_at_utc = '2026-12-25 00:00:00' WHERE state = 'NoIndex' AND identifier % 2 = 0");
        var expected = await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Indexable' OR (state = 'NoIndex' AND released_at_utc IS NOT NULL)");
        var handler = new StubHandler(HttpStatusCode.Accepted);

        await RunJobAsync(Now, handler);
        var checksum = await ChecksumAsync("page_index_states");
        await RunJobAsync(Now.AddMinutes(15), handler);

        Assert.True(expected > 0);
        Assert.Equal(expected, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE index_now_submitted_at_utc = '2027-01-01 12:00:00'"));
        Assert.Equal(expected, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE index_now_submitted_at_utc IS NOT NULL"));
        Assert.Equal(checksum, await ChecksumAsync("page_index_states"));
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task APageSubmittedTodayStaysUnmarkedForTheDayAfterASecondChangeAndAFailedResponseMarksNothing()
    {
        await ExecuteAsync("UPDATE page_index_states SET index_now_submitted_at_utc = NULL, released_at_utc = NULL");
        await ExecuteAsync("UPDATE page_index_states SET state = 'Hidden' WHERE identifier <> (SELECT first_page.identifier FROM (SELECT MIN(identifier) AS identifier FROM page_index_states) AS first_page)");
        await ExecuteAsync("UPDATE page_index_states SET state = 'Indexable', content_changed_at_utc = '2026-12-20 00:00:00' WHERE state <> 'Hidden'");

        await RunJobAsync(Now, new StubHandler(HttpStatusCode.TooManyRequests));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE index_now_submitted_at_utc IS NOT NULL"));

        await RunJobAsync(Now, new StubHandler(HttpStatusCode.OK));
        await ExecuteAsync("UPDATE page_index_states SET content_changed_at_utc = '2027-01-01 13:00:00' WHERE state = 'Indexable'");
        var secondHandler = new StubHandler(HttpStatusCode.OK);
        await RunJobAsync(Now.AddHours(2), secondHandler);

        Assert.Empty(secondHandler.Requests);
        Assert.Equal("2027-01-01 12:00:00", await StringAsync("SELECT DATE_FORMAT(index_now_submitted_at_utc, '%Y-%m-%d %H:%i:%s') FROM page_index_states WHERE state = 'Indexable'"));
    }

    private async Task RunJobAsync(DateTime startedAtUtc, StubHandler handler)
    {
        var overrides = new Dictionary<string, string?>
        {
            ["IndexNow:Enabled"] = "true",
            ["IndexNow:Key"] = Key,
            ["IndexNow:LiveDatabaseName"] = new MySqlConnector.MySqlConnectionStringBuilder(fixture.ConnectionString).Database,
        };
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexNowSubmissionJob.json"), optional: false)
            .AddInMemoryCollection(overrides)
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(startedAtUtc)));
            services.AddSingleton<IConfiguration>(configuration);
            services.AddIndexNowSubmissionJob(configuration);
            services.AddHttpClient(IndexNowSubmissionJobOptions.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();

        var result = await job.RunStepAsync(Context(startedAtUtc), CancellationToken.None);

        Assert.True(result.IsComplete, result.Summary);
    }

    private async Task ExecuteAsync(string statement) => await ScalarObjectAsync(statement);

    private async Task<long> ScalarAsync(string statement) =>
        Convert.ToInt64(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<string?> StringAsync(string statement) =>
        Convert.ToString(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<object?> ScalarObjectAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return await command.ExecuteScalarAsync();
    }

    private async Task<long> ChecksumAsync(string tableName)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Fixed table names from the tests above.
        command.CommandText = $"CHECKSUM TABLE {tableName}";
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return reader.GetInt64(1);
    }
}
