using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MarketCapitalisationJob;

/// <summary>The scopes and sums of <see cref="CapitalisationSnapshotBuilder"/> against hand-computed values (ING-033).</summary>
public sealed class CapitalisationSnapshotBuilderTests
{
    private static readonly DateTime SnapshotAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static CapitalisationCatalogue Catalogue(long? firstSupply = null, long? fifthSupply = null, long? thirdSupply = null) => new(
        1,
        [10, 11],
        [new CapitalisationCategoryRow(100, null), new CapitalisationCategoryRow(101, 100), new CapitalisationCategoryRow(102, null)],
        [
            new CapitalisationVariantRow(1, 10, 101, firstSupply),
            new CapitalisationVariantRow(2, 10, 100, null),
            new CapitalisationVariantRow(3, 11, null, thirdSupply),
            new CapitalisationVariantRow(4, 11, null, null),
            new CapitalisationVariantRow(5, 11, 101, fifthSupply),
        ]);

    private static readonly Dictionary<int, CapitalisationPrice> Prices = new()
    {
        [1] = new CapitalisationPrice(10.00m, 3),
        [2] = new CapitalisationPrice(20.00m, 2),
        [3] = new CapitalisationPrice(5.00m, 1),
        [5] = new CapitalisationPrice(2.50m, 4),
    };

    private static readonly Dictionary<int, IReadOnlyList<int>> Totals = new()
    {
        [1] = [4, 6, 8],
        [2] = [5, 5],
        [3] = [100],
        [4] = [3],
        [5] = [1, 2, 3, 4],
    };

    [Fact]
    public void Each_scope_is_the_hand_computed_sum_of_price_times_the_median_supply_of_its_variants()
    {
        var rows = CapitalisationSnapshotBuilder.Build(Catalogue(), Prices, Totals, SnapshotAtUtc, isDailyClose: false, minimumMarketplaces: 2);

        // v1: 10.00 x median(4, 6, 8) = 60.00. v2: 20.00 x 5 = 100.00. v5: 2.50 x median(1, 2, 3, 4) = 2.5 -> 6.25.
        // v3 has one marketplace and v4 has no price.
        Assert.Equal(166.25m, Row(rows, CapitalisationScopeType.Game, 1).ListedValue);
        Assert.Equal(160.00m, Row(rows, CapitalisationScopeType.ItemClass, 10).ListedValue);
        Assert.Equal(6.25m, Row(rows, CapitalisationScopeType.ItemClass, 11).ListedValue);
        Assert.Equal(66.25m, Row(rows, CapitalisationScopeType.Category, 101).ListedValue);
        Assert.Equal(0m, Row(rows, CapitalisationScopeType.Category, 102).ListedValue);
    }

    [Fact]
    public void A_category_includes_its_children()
    {
        var rows = CapitalisationSnapshotBuilder.Build(Catalogue(), Prices, Totals, SnapshotAtUtc, isDailyClose: false, minimumMarketplaces: 2);

        var parent = Row(rows, CapitalisationScopeType.Category, 100);
        Assert.Equal(166.25m, parent.ListedValue);
        Assert.Equal(3, parent.VariantCount);
        Assert.Equal(3, parent.PricedVariantCount);
    }

    [Fact]
    public void Variant_counts_cover_every_variant_and_priced_counts_only_those_from_enough_marketplaces()
    {
        var rows = CapitalisationSnapshotBuilder.Build(Catalogue(), Prices, Totals, SnapshotAtUtc, isDailyClose: false, minimumMarketplaces: 2);

        var game = Row(rows, CapitalisationScopeType.Game, 1);
        Assert.Equal(5, game.VariantCount);
        Assert.Equal(3, game.PricedVariantCount);
        Assert.Equal(3, Row(rows, CapitalisationScopeType.ItemClass, 11).VariantCount);
        Assert.Equal(1, Row(rows, CapitalisationScopeType.ItemClass, 11).PricedVariantCount);
    }

    [Fact]
    public void A_variant_with_one_marketplace_is_excluded_from_the_game_total_and_counted_again_when_one_marketplace_is_enough()
    {
        var strict = CapitalisationSnapshotBuilder.Build(Catalogue(), Prices, Totals, SnapshotAtUtc, isDailyClose: false, minimumMarketplaces: 2);
        var lenient = CapitalisationSnapshotBuilder.Build(Catalogue(), Prices, Totals, SnapshotAtUtc, isDailyClose: false, minimumMarketplaces: 1);

        Assert.Equal(166.25m, Row(strict, CapitalisationScopeType.Game, 1).ListedValue);
        Assert.Equal(166.25m + (5.00m * 100), Row(lenient, CapitalisationScopeType.Game, 1).ListedValue);
    }

    [Fact]
    public void Without_any_estimated_supply_the_estimated_capitalisation_is_null_everywhere()
    {
        var rows = CapitalisationSnapshotBuilder.Build(Catalogue(), Prices, Totals, SnapshotAtUtc, isDailyClose: false, minimumMarketplaces: 2);

        Assert.All(rows, row => Assert.Null(row.EstimatedCapitalisation));
    }

    [Fact]
    public void The_estimated_capitalisation_sums_the_counted_variants_that_have_a_supply_and_is_null_where_none_has()
    {
        // v1 has 1,000 units and v5 has 10; v2 has none (not summed, not a reason for null); v3 has 50 units but one marketplace.
        var rows = CapitalisationSnapshotBuilder.Build(
            Catalogue(firstSupply: 1000, fifthSupply: 10, thirdSupply: 50),
            Prices,
            Totals,
            SnapshotAtUtc,
            isDailyClose: false,
            minimumMarketplaces: 2);

        Assert.Equal(10_025.00m, Row(rows, CapitalisationScopeType.Game, 1).EstimatedCapitalisation);
        Assert.Equal(10_000.00m, Row(rows, CapitalisationScopeType.ItemClass, 10).EstimatedCapitalisation);
        Assert.Equal(25.00m, Row(rows, CapitalisationScopeType.ItemClass, 11).EstimatedCapitalisation);
        Assert.Equal(10_025.00m, Row(rows, CapitalisationScopeType.Category, 101).EstimatedCapitalisation);
        Assert.Equal(10_025.00m, Row(rows, CapitalisationScopeType.Category, 100).EstimatedCapitalisation);
        Assert.Null(Row(rows, CapitalisationScopeType.Category, 102).EstimatedCapitalisation);
    }

    [Fact]
    public void There_is_one_row_per_scope_with_the_given_time_and_flag_and_the_game_row_comes_first()
    {
        var rows = CapitalisationSnapshotBuilder.Build(Catalogue(), Prices, Totals, SnapshotAtUtc, isDailyClose: true, minimumMarketplaces: 2);

        Assert.Equal(6, rows.Count);
        Assert.Equal(CapitalisationScopeType.Game, rows[0].ScopeType);
        Assert.All(rows, row =>
        {
            Assert.Equal(SnapshotAtUtc, row.SnapshotAtUtc);
            Assert.True(row.IsDailyClose);
        });
        Assert.Equal(rows.Count, rows.Select(row => (row.ScopeType, row.ScopeIdentifier)).Distinct().Count());
    }

    [Fact]
    public void A_variant_without_daily_rows_has_a_listed_supply_of_zero_but_is_still_priced()
    {
        var rows = CapitalisationSnapshotBuilder.Build(
            Catalogue(),
            Prices,
            new Dictionary<int, IReadOnlyList<int>>(),
            SnapshotAtUtc,
            isDailyClose: false,
            minimumMarketplaces: 2);

        var game = Row(rows, CapitalisationScopeType.Game, 1);
        Assert.Equal(0m, game.ListedValue);
        Assert.Equal(3, game.PricedVariantCount);
    }

    private static MarketCapitalisationSnapshot Row(IReadOnlyList<MarketCapitalisationSnapshot> rows, CapitalisationScopeType type, int identifier)
    {
        return Assert.Single(rows, row => row.ScopeType == type && row.ScopeIdentifier == identifier);
    }
}
