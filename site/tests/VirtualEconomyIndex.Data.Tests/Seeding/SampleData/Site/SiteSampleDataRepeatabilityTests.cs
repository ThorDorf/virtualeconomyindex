using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Testing;
using static VirtualEconomyIndex.Data.Tests.Seeding.PricesSampleDatabaseQueries;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

[Trait("Category", "Integration")]
public sealed class SiteSampleDataRepeatabilityTests : IAsyncLifetime
{
    private readonly SeededSampleDatabase first = new();
    private readonly MySqlContainerFixture second = new();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(first.InitializeAsync(), second.InitializeAsync());
    }

    public async Task DisposeAsync()
    {
        await first.DisposeAsync();
        await second.DisposeAsync();
    }

    [Fact]
    public async Task Seeding_twice_gives_identical_page_content_and_account_rows_and_a_second_run_writes_nothing()
    {
        await using var services = SampleDataTestHost.Create(second.ConnectionString);
        await using (var scope = services.CreateAsyncScope())
        {
            Assert.True(await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>()
                .SeedAsync(SampleDataTestHost.SampleTimeUtc, CancellationToken.None));
        }

        await using (var scope = services.CreateAsyncScope())
        {
            Assert.False(await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>()
                .SeedAsync(SampleDataTestHost.SampleTimeUtc, CancellationToken.None));
        }

        foreach (var (table, orderBy) in new[]
        {
            ("page_index_states", "identifier"),
            ("search_documents", "identifier"),
            ("content_pages", "identifier"),
            ("internal_links", "source_page_identifier, target_url_path"),
            ("crawler_hits_daily", "hit_date, crawler_name, page_type, status_code"),
            ("users", "identifier"),
            ("alerts", "identifier"),
            ("notification_outbox", "identifier"),
            ("portfolio_valuation_daily", "portfolio_identifier, valuation_date"),
            ("inventory_imports", "identifier"),
            ("newsletter_subscriptions", "identifier"),
        })
        {
            var firstRows = await DumpAsync(first.Container.ConnectionString, table, orderBy);
            var secondRows = await DumpAsync(second.ConnectionString, table, orderBy);
            Assert.NotEmpty(firstRows);
            Assert.Equal(firstRows, secondRows);
        }
    }

    private static async Task<List<string>> DumpAsync(string connectionString, string table, string orderBy) =>
        (await RowsAsync(connectionString, $"SELECT * FROM {table} ORDER BY {orderBy}"))
            .Select(row => string.Join('|', row.Select(value => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture))))
            .ToList();
}
