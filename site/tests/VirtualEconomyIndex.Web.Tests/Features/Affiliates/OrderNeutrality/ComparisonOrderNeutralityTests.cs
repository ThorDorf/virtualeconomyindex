using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.OrderNeutrality;

/// <summary>
/// Whether a marketplace pays us never changes the order, the tie-break or the total buyer prices of a comparison table
/// (plan section 5.2 rule 7, decisions PROD-1 and MON-5). The sample data set is read for five variants with every
/// marketplace's <c>AffiliateEnabled</c> switched off and then on through configuration; the rows must be identical.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ComparisonOrderNeutralityTests
{
    private const int VariantCount = 5;

    private readonly DatabaseFixture fixture;

    public ComparisonOrderNeutralityTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task Flipping_AffiliateEnabled_for_every_marketplace_changes_neither_order_nor_prices()
    {
        var variantIdentifiers = await FindPricedVariantIdentifiersAsync();
        var connectorNames = await FindMarketplaceConnectorNamesAsync();
        Assert.Equal(VariantCount, variantIdentifiers.Count);
        Assert.NotEmpty(connectorNames);

        var withoutAffiliate = await ReadAllAsync(variantIdentifiers, CreateConfiguration(connectorNames, affiliateEnabled: false));
        var withAffiliate = await ReadAllAsync(variantIdentifiers, CreateConfiguration(connectorNames, affiliateEnabled: true));

        Assert.All(withoutAffiliate, comparison => Assert.True(comparison.Rows.Count >= 2, "The variant needs at least two priced marketplaces to test an order."));
        Assert.Equal(withoutAffiliate.Count, withAffiliate.Count);
        for (var index = 0; index < withoutAffiliate.Count; index++)
        {
            Assert.Equal(
                withoutAffiliate[index].Rows.Select(row => row.MarketplaceSlug).ToArray(),
                withAffiliate[index].Rows.Select(row => row.MarketplaceSlug).ToArray());
            Assert.Equal(
                withoutAffiliate[index].Rows.Select(row => row.TotalBuyerPrice!.Amount).ToArray(),
                withAffiliate[index].Rows.Select(row => row.TotalBuyerPrice!.Amount).ToArray());
        }
    }

    [Fact]
    public async Task Order_is_total_buyer_price_ascending_with_ties_broken_by_the_most_recent_observation()
    {
        var variantIdentifiers = await FindPricedVariantIdentifiersAsync();
        var comparisons = await ReadAllAsync(variantIdentifiers, fixture.SampleConfiguration);

        Assert.Equal(VariantCount, comparisons.Count);
        foreach (var comparison in comparisons)
        {
            for (var index = 1; index < comparison.Rows.Count; index++)
            {
                var previous = comparison.Rows[index - 1];
                var current = comparison.Rows[index];

                Assert.True(
                    previous.TotalBuyerPrice!.Amount <= current.TotalBuyerPrice!.Amount,
                    $"Variant {comparison.VariantIdentifier}: {previous.MarketplaceSlug} is listed before {current.MarketplaceSlug} but costs more.");
                if (previous.TotalBuyerPrice!.Amount == current.TotalBuyerPrice!.Amount)
                {
                    Assert.True(
                        previous.ListedAsk.ObservedAtUtc >= current.ListedAsk.ObservedAtUtc,
                        $"Variant {comparison.VariantIdentifier}: a tie between {previous.MarketplaceSlug} and {current.MarketplaceSlug} is not broken by the most recent observation.");
                }
            }
        }
    }

    private static IConfiguration CreateConfiguration(IEnumerable<string> connectorNames, IConfiguration baseConfiguration, bool affiliateEnabled)
    {
        var overrides = connectorNames.ToDictionary(
            connectorName => $"Marketplaces:{connectorName}:AffiliateEnabled",
            _ => (string?)(affiliateEnabled ? "true" : "false"));
        return new ConfigurationBuilder().AddConfiguration(baseConfiguration).AddInMemoryCollection(overrides).Build();
    }

    private IConfiguration CreateConfiguration(IEnumerable<string> connectorNames, bool affiliateEnabled) =>
        CreateConfiguration(connectorNames, fixture.SampleConfiguration, affiliateEnabled);

    /// <summary>Reads each variant through a new provider, so no cached result of an earlier run is reused.</summary>
    private async Task<List<MarketplaceComparisonReadModel>> ReadAllAsync(IReadOnlyList<int> variantIdentifiers, IConfiguration configuration)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketplaceComparisonQuery(configuration));
        var query = provider.GetRequiredService<IMarketplaceComparisonQuery>();

        var comparisons = new List<MarketplaceComparisonReadModel>();
        foreach (var variantIdentifier in variantIdentifiers)
        {
            var comparison = await query.GetAsync(variantIdentifier, CancellationToken.None);
            Assert.NotNull(comparison);
            comparisons.Add(comparison);
        }

        return comparisons;
    }

    private async Task<List<int>> FindPricedVariantIdentifiersAsync()
    {
        const string commandText =
            """
            SELECT variant_identifier
            FROM marketplace_listing_summaries
            WHERE lowest_price IS NOT NULL
            GROUP BY variant_identifier
            HAVING COUNT(*) >= 2
            ORDER BY COUNT(*) DESC, variant_identifier
            LIMIT 5
            """;
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(commandText, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var identifiers = new List<int>();
        while (await reader.ReadAsync())
        {
            identifiers.Add(reader.GetInt32(0));
        }

        return identifiers;
    }

    private async Task<List<string>> FindMarketplaceConnectorNamesAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT connector_name FROM marketplaces", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var names = new List<string>();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }
}
