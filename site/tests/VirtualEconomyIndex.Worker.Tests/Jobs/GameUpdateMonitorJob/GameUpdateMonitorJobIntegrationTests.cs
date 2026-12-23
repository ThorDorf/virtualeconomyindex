using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.GameUpdates;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.GameUpdateMonitorJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.GameUpdateMonitorJob;

/// <summary>The game update monitor with a feed and an index calculation in memory, on the sample database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameUpdateMonitorJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string UpdateCount = "SELECT COUNT(*) FROM game_updates WHERE source_name = 'SteamNewsFeed'";
    private const string OpenCount = "SELECT COUNT(*) FROM game_updates WHERE event_mode_started_at_utc IS NOT NULL AND event_mode_ended_at_utc IS NULL";
    private const string NoticeCount = "SELECT COUNT(*) FROM notification_outbox WHERE deduplication_key LIKE 'game-update:%'";

    private static readonly DateTime StartUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider timeProvider = new(new DateTimeOffset(StartUtc));
    private readonly FakeFeed feed = new();
    private readonly FakeRunner runner = new();

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await ExecuteAsync("DELETE FROM index_values; UPDATE indexes SET current_value_at_utc = '2027-01-01 11:55:00'");
        feed.Posts.Add(Post("old", "Counter-Strike 2 Update", StartUtc.AddDays(-3)));
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_first_run_stores_the_posts_without_event_mode_and_without_telling_anyone()
    {
        feed.Posts.Add(Post("fresh", "A fresh post", StartUtc.AddHours(-1)));

        await RunAsync();
        await RunAsync();

        Assert.Equal(2, await CountAsync(UpdateCount));
        Assert.Equal(0, await CountAsync(OpenCount));
        Assert.Equal(0, await CountAsync(NoticeCount));
        Assert.Equal("counter-strike-2-update-2026-12-29", await ReadAsync("SELECT slug FROM game_updates WHERE source_key = 'old'"));
        Assert.Equal("Detected", await ReadAsync("SELECT status FROM game_updates WHERE source_key = 'old'"));
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public async Task A_new_post_starts_event_mode_and_tells_the_owner_once_until_the_window_closes()
    {
        await RunAsync();
        await ExecuteAsync("INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, coverage_percent, constituent_count, is_final) SELECT identifier, 'Hourly', '2027-01-01 11:00:00', 987.65, 100, 1, 0 FROM indexes WHERE slug = 'cs2-100'");
        feed.Posts.Add(Post("new", "The Fever Case", StartUtc.AddMinutes(-4)));
        feed.Posts.Add(Post("late", "Found after an outage", StartUtc.AddDays(-2)));

        await RunAsync();
        await RunAsync();

        Assert.Equal(3, await CountAsync(UpdateCount));
        Assert.Equal(1, await CountAsync(OpenCount));
        Assert.Equal(1, await CountAsync(NoticeCount));
        Assert.Equal("987.6500", await ReadAsync("SELECT index_value_before FROM game_updates WHERE source_key = 'new'"));
        Assert.Equal("Telegram|12345|OwnerGameUpdate|Pending|The Fever Case", await ReadAsync(
            "SELECT CONCAT_WS('|', channel_type, recipient_address, template_name, status, JSON_UNQUOTE(JSON_EXTRACT(payload, '$.title'))) FROM notification_outbox WHERE deduplication_key LIKE 'game-update:%'"));
        Assert.Empty(runner.Calls);

        // The headline value is now older than 15 minutes, so the open window asks for a new one.
        timeProvider.Advance(TimeSpan.FromMinutes(20));
        await RunAsync();
        Assert.Single(runner.Calls);

        timeProvider.Advance(TimeSpan.FromHours(24));
        await RunAsync();
        Assert.Equal(0, await CountAsync(OpenCount));
        Assert.Equal("2027-01-02 12:00:00", await ReadAsync("SELECT DATE_FORMAT(event_mode_ended_at_utc, '%Y-%m-%d %H:%i:%s') FROM game_updates WHERE source_key = 'new'"));
        Assert.Single(runner.Calls);
    }

    [Fact]
    public async Task Nobody_is_told_without_a_recipient()
    {
        await RunAsync(recipient: null);
        feed.Posts.Add(Post("new", "The Fever Case", StartUtc.AddMinutes(-4)));

        await RunAsync(recipient: null);

        Assert.Equal(1, await CountAsync(OpenCount));
        Assert.Equal(0, await CountAsync(NoticeCount));
    }

    [Theory]
    [InlineData(1000, 950, 1)]
    [InlineData(1000, 1050, 1)]
    [InlineData(1000, 961, 0)]
    public async Task A_sharp_index_move_starts_event_mode_once_a_day(int before, int now, int expected)
    {
        await RunAsync();
        await AddHourlyAsync(StartUtc.AddHours(-7), before);
        await AddHourlyAsync(StartUtc, now);

        await RunAsync();
        await ExecuteAsync("UPDATE game_updates SET event_mode_ended_at_utc = event_mode_started_at_utc WHERE source_name = 'Manual'");
        await RunAsync();

        Assert.Equal(expected, await CountAsync("SELECT COUNT(*) FROM game_updates WHERE source_key = 'index-move:cs2-100:2027-01-01' AND status = 'Ignored' AND update_type = 'Other'"));
        Assert.Equal(expected, await CountAsync(NoticeCount));
    }

    [Fact]
    public async Task A_stored_update_gets_the_index_value_that_is_calculated_later()
    {
        await RunAsync();
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM game_updates WHERE source_key = 'old' AND index_value_before IS NULL"));

        await AddHourlyAsync(StartUtc.AddDays(-3).AddHours(-1), 1234);
        await RunAsync();

        Assert.Equal("1234.0000", await ReadAsync("SELECT index_value_before FROM game_updates WHERE source_key = 'old'"));
    }

    [Fact]
    public async Task Values_far_apart_after_an_outage_are_not_a_sharp_move()
    {
        await RunAsync();
        await AddHourlyAsync(StartUtc.AddHours(-17), 1000);
        await AddHourlyAsync(StartUtc, 900);

        await RunAsync();

        Assert.Equal(0, await CountAsync(OpenCount));
    }

    [Fact]
    public async Task A_failed_feed_fails_the_run_after_the_other_steps_are_done()
    {
        await RunAsync();
        await AddHourlyAsync(StartUtc.AddHours(-6), 1000);
        await AddHourlyAsync(StartUtc, 900);
        feed.Failure = new HttpRequestException("503");

        await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync());

        Assert.Equal(1, await CountAsync(OpenCount));
    }

    [Fact]
    public async Task A_released_item_gets_its_first_price_once_two_marketplaces_list_it()
    {
        await RunAsync();
        await ExecuteAsync("""
            UPDATE game_update_entities SET first_observed_price = NULL, first_observed_at_utc = NULL;
            UPDATE reference_prices SET marketplace_count = 1;
            """);
        await RunAsync();
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM game_update_entities WHERE first_observed_price IS NOT NULL"));

        await ExecuteAsync("UPDATE reference_prices SET marketplace_count = 2");
        await RunAsync();
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM game_update_entities WHERE first_observed_price > 0 AND first_observed_at_utc IS NOT NULL"));

        var first = await ReadAsync("SELECT SUM(first_observed_price) FROM game_update_entities");
        await ExecuteAsync("UPDATE reference_prices SET price = price * 2");
        await RunAsync();
        Assert.Equal(first, await ReadAsync("SELECT SUM(first_observed_price) FROM game_update_entities"));
    }

    private static GameNewsPost Post(string key, string title, DateTime publishedAtUtc) =>
        new(key, title, "https://steamcommunity.com/games/CSGO/announcements/detail/" + key, publishedAtUtc, "steam_community_announcements");

    private async Task RunAsync(string? recipient = "12345")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["GameUpdates:Sources:cs2:NewsFeedUrl"] = "news",
                [GameUpdateMonitorJobOptions.OwnerRecipientKey] = recipient,
            })
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(timeProvider);
            services.AddOptions<GameUpdateSourcesOptions>().Bind(configuration.GetSection(GameUpdateSourcesOptions.SectionName));
            services.AddSingleton<IGameNewsFeedSource>(feed);
            services.AddSingleton<IIndexCalculationRunner>(runner);
            services.AddGameUpdateMonitorJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(candidate => candidate.Name == "GameUpdateMonitorJob");
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        await job.RunStepAsync(new JobStepContext(1, nowUtc, nowUtc.AddSeconds(45), nowUtc, null, null), CancellationToken.None);
    }

    private Task AddHourlyAsync(DateTime periodStartUtc, int value) => ExecuteAsync(string.Create(
        CultureInfo.InvariantCulture,
        $"INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, coverage_percent, constituent_count, is_final) SELECT identifier, 'Hourly', '{periodStartUtc:yyyy-MM-dd HH:mm:ss}', {value}, 100, 1, 0 FROM indexes WHERE slug = 'cs2-100'"));

    private async Task<int> CountAsync(string statement) => int.Parse((await ReadAsync(statement))!, CultureInfo.InvariantCulture);

    private async Task<string?> ReadAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return Convert.ToString(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private async Task ExecuteAsync(string statements)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statements;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private sealed class FakeFeed : IGameNewsFeedSource
    {
        public List<GameNewsPost> Posts { get; } = [];

        public Exception? Failure { get; set; }

        public Task<IReadOnlyList<GameNewsPost>> GetLatestAsync(string gameSlug, CancellationToken cancellationToken) =>
            Failure is null ? Task.FromResult<IReadOnlyList<GameNewsPost>>([.. Posts]) : throw Failure;
    }

    private sealed class FakeRunner : IIndexCalculationRunner
    {
        public List<DateTime> Calls { get; } = [];

        public Task<IndexCalculationSummary> CalculateAsync(DateTime asOfUtc, CancellationToken cancellationToken)
        {
            Calls.Add(asOfUtc);
            return Task.FromResult(new IndexCalculationSummary(asOfUtc, []));
        }
    }
}
