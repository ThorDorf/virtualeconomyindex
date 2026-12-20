using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2100;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDefinitions.VeiCs2100;

/// <summary>The selection rule against MySQL 8.4 with the launch schema and the sample data set (rule 13 of the workstream).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class VeiCs2100IntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateOnly AsOf = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Selecting_twice_over_the_sample_data_gives_the_same_ordered_candidates_and_writes_nothing()
    {
        var checksumBefore = await ChecksumAsync("index_constituents");

        var first = await SelectAsync(constituentCount: 100);
        var second = await SelectAsync(constituentCount: 100);

        Assert.NotEmpty(first);
        Assert.Equal(first, second);
        Assert.Equal(checksumBefore, await ChecksumAsync("index_constituents"));
        Assert.Equal(first.OrderByDescending(candidate => candidate.WeightingValue).ThenBy(candidate => candidate.VariantIdentifier), first);
        Assert.All(first, candidate => Assert.True(candidate.WeightingValue > 0m));
    }

    [Fact]
    public async Task Only_variants_of_weapon_skins_knives_and_gloves_that_are_not_souvenirs_and_one_per_item_are_selected()
    {
        var selected = await SelectAsync(constituentCount: 100);

        var identifiers = string.Join(",", selected.Select(candidate => candidate.VariantIdentifier.ToString(CultureInfo.InvariantCulture)));
        Assert.Equal(selected.Count, await ScalarAsync($"SELECT COUNT(DISTINCT item_identifier) FROM item_variants WHERE identifier IN ({identifiers})"));
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM item_variants AS variant INNER JOIN items AS item ON item.identifier = variant.item_identifier "
            + "INNER JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier "
            + $"WHERE variant.identifier IN ({identifiers}) AND (item_class.class_key NOT IN ('WeaponSkin', 'Knife', 'Gloves') "
            + "OR JSON_EXTRACT(variant.attributes, '$.isSouvenir') = TRUE)"));
    }

    [Fact]
    public async Task A_variant_whose_liquidity_score_falls_below_the_minimum_leaves_the_selection()
    {
        var before = await SelectAsync(constituentCount: 100);
        var removed = before[0].VariantIdentifier;
        await ExecuteAsync($"UPDATE reference_prices SET liquidity_score = 10 WHERE variant_identifier = {removed}");

        var after = await SelectAsync(constituentCount: 100);

        Assert.DoesNotContain(after, candidate => candidate.VariantIdentifier == removed);
        Assert.InRange(after.Count, before.Count - 1, before.Count); // another variant of the same item may take its place
    }

    [Fact]
    public async Task The_constituent_count_limits_the_selection_to_the_top_candidates()
    {
        var all = await SelectAsync(constituentCount: 0);
        Assert.True(all.Count >= 2);

        var top = await SelectAsync(constituentCount: 2);

        Assert.Equal(all.Take(2), top);
    }

    private async Task<IReadOnlyList<IndexCandidate>> SelectAsync(int constituentCount)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexVeiCs2100.json"), optional: false)
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddVeiCs2100(configuration);
            services.AddSingleton<IConfiguration>(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var rule = scope.ServiceProvider.GetServices<IIndexSelectionRule>().OfType<VeiCs2100SelectionRule>().Single();
        var definition = new IndexDefinitionOptions
        {
            Slug = "cs2-100",
            GameSlug = "cs2",
            SelectionRule = "VeiCs2100",
            ConstituentCount = constituentCount,
        };

        // The sample data has no constituents for any index, so the first-rebalance thresholds apply.
        return await rule.SelectAsync(definition, 1, AsOf, CancellationToken.None);
    }

    private async Task<long> ScalarAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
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
        await reader.ReadAsync();
        return reader.GetInt64(1);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
