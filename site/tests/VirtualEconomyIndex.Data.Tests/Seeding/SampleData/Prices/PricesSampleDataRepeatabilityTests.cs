using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Testing;
using static VirtualEconomyIndex.Data.Tests.Seeding.PricesSampleDatabaseQueries;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

[Trait("Category", "Integration")]
[Collection(SeedingBudgetCollection.Name)]
public sealed class PricesSampleDataRepeatabilityTests : IAsyncLifetime
{
    /// <summary>Acceptance of DAT-033: the whole seeder (parts 100 and 200) runs in under 20 seconds.</summary>
    private static readonly TimeSpan SeedingBudget = TimeSpan.FromSeconds(20);

    private readonly SeededSampleDatabase first = new();
    private readonly MySqlContainerFixture timed = new();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(first.InitializeAsync(), timed.InitializeAsync());
    }

    public async Task DisposeAsync()
    {
        await first.DisposeAsync();
        await timed.DisposeAsync();
    }

    [Fact]
    public async Task The_whole_seeder_runs_within_its_budget_and_two_databases_have_identical_prices()
    {
        await using var services = SampleDataTestHost.Create(timed.ConnectionString);
        await using var scope = services.CreateAsyncScope();
        var stopwatch = Stopwatch.StartNew();
        var seeded = await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>()
            .SeedAsync(SampleDataTestHost.SampleTimeUtc, CancellationToken.None);
        stopwatch.Stop();

        Assert.True(seeded);
        Assert.True(stopwatch.Elapsed < SeedingBudget, $"Seeding took {stopwatch.Elapsed.TotalSeconds:F1} seconds.");

        foreach (var (table, orderBy) in new[]
        {
            ("reference_price_daily", "variant_identifier, price_date"),
            ("marketplace_listing_summaries", "variant_identifier, marketplace_identifier"),
            ("reference_prices", "variant_identifier"),
            ("index_values", "index_identifier, granularity, period_start_utc"),
        })
        {
            var firstRows = await DumpAsync(first.Container.ConnectionString, table, orderBy);
            var secondRows = await DumpAsync(timed.ConnectionString, table, orderBy);
            Assert.NotEmpty(firstRows);
            Assert.Equal(firstRows, secondRows);
        }
    }

    private static async Task<List<string>> DumpAsync(string connectionString, string table, string orderBy) =>
        (await RowsAsync(connectionString, $"SELECT * FROM {table} ORDER BY {orderBy}"))
            .Select(row => string.Join('|', row.Select(value => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture))))
            .ToList();
}
