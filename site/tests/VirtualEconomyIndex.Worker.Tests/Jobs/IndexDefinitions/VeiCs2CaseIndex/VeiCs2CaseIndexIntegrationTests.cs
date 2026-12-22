using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2CaseIndex;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDefinitions.VeiCs2CaseIndex;

/// <summary>
/// ING-038 against MySQL 8.4 with the sample data set: three weapon cases, each with 4 marketplaces and 120 days of closes. The
/// last closed day is the day before the sample time.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class VeiCs2CaseIndexIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string DefinitionPath = "Indexes:Definitions:cs2-case-index:";

    private static readonly DateOnly AsOf = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc).AddDays(-1);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Every_established_case_is_selected_with_the_same_weight()
    {
        var selected = await SelectAsync();

        Assert.Equal(3, selected.Count);
        Assert.All(selected, candidate => Assert.Equal(1m, candidate.WeightingValue));
    }

    [Theory]
    [InlineData("UPDATE containers SET container_type = 'Capsule' WHERE item_identifier = (SELECT identifier FROM items WHERE default_variant_identifier = {0})")]
    [InlineData("DELETE FROM reference_price_daily WHERE variant_identifier = {0} AND price_date = '{1}' - INTERVAL 13 DAY")]
    [InlineData("UPDATE reference_price_daily SET marketplace_count = 2 WHERE variant_identifier = {0} AND price_date = '{1}'")]
    public async Task A_capsule_a_case_with_thirteen_days_and_a_case_with_two_marketplaces_are_left_out(string change)
    {
        var removed = (await SelectAsync())[0].VariantIdentifier;
        await ExecuteAsync(string.Format(CultureInfo.InvariantCulture, change, removed, Text(AsOf)));

        var selected = await SelectAsync();

        Assert.Equal(2, selected.Count);
        Assert.DoesNotContain(selected, candidate => candidate.VariantIdentifier == removed);
    }

    /// <summary>The first constitution waits for enough cases, then the index starts at its base value on the day it happens.</summary>
    [Theory]
    [InlineData("4", "NoCandidates", "Draft", 0)]
    [InlineData("3", "Constituted", "Live", 3)]
    public async Task The_index_starts_only_with_its_full_set_and_stores_that_day_as_its_base_date(string minimum, string outcome, string status, int constituents)
    {
        const string Index = "(SELECT identifier FROM indexes WHERE slug = 'cs2-case-index')";
        await ExecuteAsync($"DELETE FROM index_values WHERE index_identifier = {Index}");
        await ExecuteAsync($"DELETE FROM index_constituents WHERE index_identifier = {Index}");
        await ExecuteAsync("UPDATE indexes SET status = 'Draft', base_date = '2026-01-01' WHERE slug = 'cs2-case-index'");

        await using var provider = CreateProvider(new Dictionary<string, string?> { [DefinitionPath + "MinimumFirstConstituents"] = minimum });
        await using var scope = provider.CreateAsyncScope();
        var index = (await scope.ServiceProvider.GetRequiredService<IIndexDailyCloseStore>().ReadIndexesAsync(CancellationToken.None))
            .Single(row => row.Slug == "cs2-case-index");
        var result = await scope.ServiceProvider.GetRequiredService<IndexDailyCloseCalculator>().CloseDayAsync(index, AsOf, CancellationToken.None);

        Assert.Equal(outcome, result.Outcome);
        Assert.Equal(status, await ScalarAsync("SELECT status FROM indexes WHERE slug = 'cs2-case-index'"));
        Assert.Equal(constituents.ToString(CultureInfo.InvariantCulture), await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {Index}"));
        Assert.Equal(
            status == "Live" ? Text(AsOf.AddDays(1)) : "2026-01-01",
            await ScalarAsync("SELECT DATE_FORMAT(base_date, '%Y-%m-%d') FROM indexes WHERE slug = 'cs2-case-index'"));
    }

    private static string Text(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task<IReadOnlyList<IndexCandidate>> SelectAsync()
    {
        await using var provider = CreateProvider([]);
        await using var scope = provider.CreateAsyncScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        return await scope.ServiceProvider.GetServices<IIndexSelectionRule>().OfType<VeiCs2CaseIndexSelectionRule>().Single()
            .SelectAsync(IndexDefinitionOptions.Read(configuration, VeiCs2CaseIndexRuleOptions.IndexSlug)!, 2, AsOf, CancellationToken.None);
    }

    private ServiceProvider CreateProvider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexVeiCs2CaseIndex.json"), optional: false)
            .AddInMemoryCollection(settings)
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddIndexDailyCloseJob(configuration);
            services.AddVeiCs2CaseIndex(configuration);
        });
    }

    private async Task ExecuteAsync(string statement) => await ScalarAsync(statement);

    private async Task<string?> ScalarAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        return Convert.ToString(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }
}
