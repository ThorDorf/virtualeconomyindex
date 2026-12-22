using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.Cs2ListedMarketCapitalisation;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDefinitions.Cs2ListedMarketCapitalisation;

/// <summary>ING-039 against MySQL 8.4: which snapshot is the value of the index "CS2 listed market capitalisation".</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Cs2ListedMarketCapitalisationIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    /// <summary>Any index of Counter-Strike 2: the provider reads the game of the index.</summary>
    private const short IndexOfTheGame = 1;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await ExecuteAsync("DELETE FROM market_capitalisation_snapshots");
        await AddAsync("2027-01-02 00:00:00", isDailyClose: true, value: 900, priced: 50);
        await AddAsync("2027-01-02 09:00:00", isDailyClose: false, value: 1000, priced: 50);
        await AddAsync("2027-01-02 10:00:00", isDailyClose: false, value: 1100, priced: 50);
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Theory]
    [InlineData("2027-01-02T10:00:00Z", 1100)]
    [InlineData("2027-01-02T12:00:00Z", 1100)]
    [InlineData("2027-01-02T13:00:00Z", null)]
    [InlineData("2027-01-02T00:00:00Z", 900)]
    [InlineData("2027-01-03T00:00:00Z", null)]
    public async Task The_newest_hourly_value_counts_for_two_hours_and_midnight_takes_the_daily_close(string asOf, int? expected)
    {
        Assert.Equal(expected, await ReadAsync(asOf));
    }

    [Fact]
    public async Task A_snapshot_without_a_price_is_no_value_of_zero()
    {
        await AddAsync("2027-01-05 00:00:00", isDailyClose: true, value: 0, priced: 0);
        await AddAsync("2027-01-05 01:00:00", isDailyClose: false, value: 0, priced: 0);

        Assert.Null(await ReadAsync("2027-01-05T00:00:00Z"));
        Assert.Null(await ReadAsync("2027-01-05T01:00:00Z"));
    }

    private async Task<decimal?> ReadAsync(string asOf)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexCs2ListedMarketCapitalisation.json"), optional: false)
            .Build();
        await using var provider = fixture.CreateServiceProvider(services => services.AddCs2ListedMarketCapitalisation(configuration));
        await using var scope = provider.CreateAsyncScope();
        var values = scope.ServiceProvider.GetServices<IIndexDirectValueProvider>().Single();
        Assert.Equal(IndexDefinitionOptions.Read(configuration, Cs2ListedMarketCapitalisationOptions.IndexSlug)!.SelectionRule, values.SelectionRuleName);
        return await values.GetValueAsync(IndexOfTheGame, DateTime.Parse(asOf, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal), CancellationToken.None);
    }

    private Task AddAsync(string at, bool isDailyClose, int value, int priced) => ExecuteAsync(
        "INSERT INTO market_capitalisation_snapshots (scope_type, scope_identifier, snapshot_at_utc, is_daily_close, listed_value, variant_count, priced_variant_count) "
        + string.Create(CultureInfo.InvariantCulture, $"VALUES ('Game', 1, '{at}', {isDailyClose}, {value}, 60, {priced})"));

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
