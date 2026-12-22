using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2100;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDefinitions.VeiCs2100;

public sealed class VeiCs2100SelectionRuleTests
{
    private static readonly DateOnly AsOf = new(2027, 1, 1);
    private const string Normal = """{"exterior":"FieldTested","isStatTrak":false,"isSouvenir":false}""";
    private const string Souvenir = """{"exterior":"FieldTested","isStatTrak":false,"isSouvenir":true}""";

    [Fact]
    public async Task A_fully_eligible_variant_is_selected_with_the_median_listed_value()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100); // value 1000 every day

        var selected = await SelectAsync(store);

        var candidate = Assert.Single(selected);
        Assert.Equal(1, candidate.VariantIdentifier);
        Assert.Equal(1000m, candidate.WeightingValue);
    }

    [Fact]
    public async Task The_weighting_value_is_the_median_of_close_price_times_quantity_over_the_window()
    {
        var store = new FakeStore();
        store.AddVariant(1, 1);
        for (var offset = 0; offset < 30; offset++)
        {
            // 15 days at 100 and 15 days at 300: the median of 30 values is the mean of the two middle ones.
            store.AddDay(1, AsOf.AddDays(-offset), 3, 10m, offset < 15 ? 10 : 30);
        }

        var selected = await SelectAsync(store);

        Assert.Equal(200m, Assert.Single(selected).WeightingValue);
    }

    [Fact]
    public async Task A_souvenir_variant_is_removed()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100, attributes: Souvenir);
        store.Add(2, 2, price: 10m, quantity: 100, attributes: Normal);

        var selected = await SelectAsync(store);

        Assert.Equal([2], selected.Select(candidate => candidate.VariantIdentifier));
    }

    [Fact]
    public async Task A_variant_without_attributes_is_not_a_souvenir()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100, attributes: null);

        Assert.Single(await SelectAsync(store));
    }

    [Fact]
    public async Task A_variant_with_too_few_marketplaces_on_too_many_days_is_removed()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100, marketplaceCountOnDay: offset => offset < 24 ? 3 : 2); // 24 eligible days of 30
        store.Add(2, 2, price: 10m, quantity: 100, marketplaceCountOnDay: offset => offset < 25 ? 3 : 2); // exactly 25

        var selected = await SelectAsync(store);

        Assert.Equal([2], selected.Select(candidate => candidate.VariantIdentifier));
    }

    [Fact]
    public async Task A_variant_with_fewer_than_the_minimum_marketplaces_every_day_is_removed()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100, marketplaceCountOnDay: _ => 2);

        Assert.Empty(await SelectAsync(store));
    }

    [Fact]
    public async Task A_variant_priced_below_the_minimum_price_is_removed()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 4.99m, quantity: 100000);
        store.Add(2, 2, price: 5.00m, quantity: 100);

        var selected = await SelectAsync(store);

        Assert.Equal([2], selected.Select(candidate => candidate.VariantIdentifier));
    }

    [Fact]
    public async Task The_price_is_the_newest_close_not_an_older_one()
    {
        var store = new FakeStore();
        store.AddVariant(1, 1);
        for (var offset = 0; offset < 30; offset++)
        {
            store.AddDay(1, AsOf.AddDays(-offset), 3, offset == 0 ? 4m : 50m, 100);
        }

        Assert.Empty(await SelectAsync(store));
    }

    [Fact]
    public async Task A_variant_with_a_low_or_missing_liquidity_score_is_removed()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100, liquidityScore: 49);
        store.Add(2, 2, price: 10m, quantity: 100, liquidityScore: null);
        store.Add(3, 3, price: 10m, quantity: 100, liquidityScore: 50);

        var selected = await SelectAsync(store);

        Assert.Equal([3], selected.Select(candidate => candidate.VariantIdentifier));
    }

    [Fact]
    public async Task A_variant_without_any_listed_value_is_removed()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 0);

        Assert.Empty(await SelectAsync(store));
    }

    [Fact]
    public async Task Rows_outside_the_window_do_not_count()
    {
        var store = new FakeStore();
        store.AddVariant(1, 1);
        for (var offset = 0; offset < 24; offset++)
        {
            store.AddDay(1, AsOf.AddDays(-offset), 3, 10m, 100);
        }

        for (var offset = 30; offset < 60; offset++)
        {
            store.AddDay(1, AsOf.AddDays(-offset), 3, 10m, 100);
        }

        Assert.Empty(await SelectAsync(store));
    }

    [Fact]
    public async Task One_variant_per_item_is_kept_the_one_with_the_highest_value()
    {
        var store = new FakeStore();
        store.Add(1, 7, price: 10m, quantity: 100);
        store.Add(2, 7, price: 10m, quantity: 300);
        store.Add(3, 7, price: 10m, quantity: 200);
        store.Add(4, 8, price: 10m, quantity: 50);

        var selected = await SelectAsync(store);

        Assert.Equal([2, 4], selected.Select(candidate => candidate.VariantIdentifier));
    }

    [Fact]
    public async Task A_tie_between_variants_of_one_item_goes_to_the_lower_identifier()
    {
        var store = new FakeStore();
        store.Add(5, 7, price: 10m, quantity: 100);
        store.Add(4, 7, price: 10m, quantity: 100);

        Assert.Equal([4], (await SelectAsync(store)).Select(candidate => candidate.VariantIdentifier));
    }

    [Fact]
    public async Task Candidates_are_ordered_by_value_descending_and_cut_at_the_constituent_count()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100);
        store.Add(2, 2, price: 10m, quantity: 400);
        store.Add(3, 3, price: 10m, quantity: 300);
        store.Add(4, 4, price: 10m, quantity: 200);

        var selected = await SelectAsync(store, constituentCount: 3);

        Assert.Equal([2, 3, 4], selected.Select(candidate => candidate.VariantIdentifier));
        Assert.Equal([4000m, 3000m, 2000m], selected.Select(candidate => candidate.WeightingValue));
    }

    [Fact]
    public async Task Fewer_candidates_than_the_constituent_count_are_all_returned()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100);
        store.Add(2, 2, price: 10m, quantity: 200);

        Assert.Equal(2, (await SelectAsync(store, constituentCount: 100)).Count);
    }

    [Fact]
    public async Task A_constituent_count_of_zero_means_no_limit()
    {
        var store = new FakeStore();
        for (var identifier = 1; identifier <= 5; identifier++)
        {
            store.Add(identifier, identifier, price: 10m, quantity: 100 * identifier);
        }

        Assert.Equal(5, (await SelectAsync(store, constituentCount: 0)).Count);
    }

    [Fact]
    public async Task The_first_rebalance_thresholds_apply_only_while_the_index_has_no_constituents()
    {
        // 16 days of history, all with 3 marketplaces: eligible for the first rebalance (14 of 16), not for a later one (25 of 30).
        var store = new FakeStore { HasConstituents = false };
        store.AddVariant(1, 1);
        for (var offset = 0; offset < 16; offset++)
        {
            store.AddDay(1, AsOf.AddDays(-offset), 3, 10m, 100);
        }

        Assert.Single(await SelectAsync(store));
        Assert.Equal(AsOf.AddDays(-15), store.LastFirstDate);

        store.HasConstituents = true;

        Assert.Empty(await SelectAsync(store));
        Assert.Equal(AsOf.AddDays(-29), store.LastFirstDate);
    }

    [Fact]
    public async Task The_first_rebalance_still_needs_fourteen_eligible_days()
    {
        var store = new FakeStore { HasConstituents = false };
        store.Add(1, 1, price: 10m, quantity: 100, marketplaceCountOnDay: offset => offset < 13 ? 3 : 2);

        Assert.Empty(await SelectAsync(store));
    }

    [Fact]
    public async Task The_rule_reads_the_classes_and_game_of_its_configuration()
    {
        var store = new FakeStore();

        await SelectAsync(store);

        Assert.Equal(["WeaponSkin", "Knife", "Gloves"], store.LastClassKeys);
        Assert.Equal("cs2", store.LastGameSlug);
        Assert.Equal("VeiCs2100", new VeiCs2100SelectionRule(store, Options.Create(new VeiCs2100RuleOptions { ItemClassKeys = ["WeaponSkin"] }), NullLogger<VeiCs2100SelectionRule>.Instance).SelectionRuleName);
    }

    [Fact]
    public async Task Thresholds_come_from_the_options()
    {
        var store = new FakeStore();
        store.Add(1, 1, price: 10m, quantity: 100);

        var selected = await SelectAsync(store, configure: rule => rule.MinimumPrice = 11m);

        Assert.Empty(selected);
    }

    [Fact]
    public void The_fragment_binds_to_the_documented_defaults()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexVeiCs2100.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();

        var definition = IndexDefinitionOptions.Read(configuration, "cs2-100");
        var rule = configuration.GetSection(VeiCs2100RuleOptions.SectionName).Get<VeiCs2100RuleOptions>();

        Assert.NotNull(definition);
        Assert.Equal("VEI CS2 100", definition.Name);
        Assert.Equal("cs2", definition.GameSlug);
        Assert.Equal("VeiCs2100", definition.SelectionRule);
        Assert.Equal(100, definition.ConstituentCount);
        Assert.Equal("CapitalisationWeightedCapped", definition.Weighting);
        Assert.Equal(1, definition.RebalanceDayOfMonth);
        Assert.Equal(1000m, definition.BaseValue);
        Assert.Equal("2026-12-23", definition.BaseDateUtc);
        Assert.Equal(0, definition.MinimumFirstConstituents);
        Assert.NotNull(rule);
        var defaults = new VeiCs2100RuleOptions();
        Assert.Equal(["WeaponSkin", "Knife", "Gloves"], rule.ItemClassKeys);
        Assert.Equal(defaults.MinimumMarketplaces, rule.MinimumMarketplaces);
        Assert.Equal(defaults.WindowDays, rule.WindowDays);
        Assert.Equal(defaults.MinimumEligibleDays, rule.MinimumEligibleDays);
        Assert.Equal(defaults.FirstRebalanceWindowDays, rule.FirstRebalanceWindowDays);
        Assert.Equal(defaults.FirstRebalanceMinimumEligibleDays, rule.FirstRebalanceMinimumEligibleDays);
        Assert.Equal(defaults.MinimumPrice, rule.MinimumPrice);
        Assert.Equal(defaults.MinimumLiquidityScore, rule.MinimumLiquidityScore);
        Assert.Equal(defaults.MaximumWeightPercent, rule.MaximumWeightPercent);
        Assert.Equal(5m, rule.MaximumWeightPercent);
    }

    [Fact]
    public void Options_whose_minimum_exceeds_the_window_are_rejected()
    {
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var options = new VeiCs2100RuleOptions { WindowDays = 20, MinimumEligibleDays = 25 };

        var valid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            options, new System.ComponentModel.DataAnnotations.ValidationContext(options), results, validateAllProperties: true);

        Assert.False(valid);
    }

    private static async Task<IReadOnlyList<IndexCandidate>> SelectAsync(
        FakeStore store,
        int constituentCount = 100,
        Action<VeiCs2100RuleOptions>? configure = null)
    {
        var ruleOptions = new VeiCs2100RuleOptions { ItemClassKeys = ["WeaponSkin", "Knife", "Gloves"] };
        configure?.Invoke(ruleOptions);
        var rule = new VeiCs2100SelectionRule(store, Options.Create(ruleOptions), NullLogger<VeiCs2100SelectionRule>.Instance);
        var definition = new IndexDefinitionOptions
        {
            Slug = "cs2-100",
            GameSlug = "cs2",
            SelectionRule = "VeiCs2100",
            ConstituentCount = constituentCount,
        };
        return await rule.SelectAsync(definition, 1, AsOf, CancellationToken.None);
    }

    private sealed class FakeStore : IVeiCs2100Store
    {
        private readonly List<VeiCs2100Variant> variants = [];
        private readonly List<VeiCs2100Day> days = [];

        public bool HasConstituents { get; set; } = true;

        public DateOnly LastFirstDate { get; private set; }

        public IReadOnlyList<string> LastClassKeys { get; private set; } = [];

        public string LastGameSlug { get; private set; } = string.Empty;

        public void AddVariant(int variantIdentifier, int itemIdentifier, string? attributes = Normal, int? liquidityScore = 80) =>
            variants.Add(new VeiCs2100Variant(variantIdentifier, itemIdentifier, attributes, liquidityScore));

        public void AddDay(int variantIdentifier, DateOnly date, int marketplaceCount, decimal? price, int quantity) =>
            days.Add(new VeiCs2100Day(variantIdentifier, date, marketplaceCount, price, quantity));

        /// <summary>A variant with 30 daily rows of the same price and quantity; <paramref name="marketplaceCountOnDay"/> gets the age of the day in days.</summary>
        public void Add(
            int variantIdentifier,
            int itemIdentifier,
            decimal price,
            int quantity,
            string? attributes = Normal,
            int? liquidityScore = 80,
            Func<int, int>? marketplaceCountOnDay = null)
        {
            AddVariant(variantIdentifier, itemIdentifier, attributes, liquidityScore);
            for (var offset = 0; offset < 30; offset++)
            {
                AddDay(variantIdentifier, AsOf.AddDays(-offset), marketplaceCountOnDay?.Invoke(offset) ?? 3, price, quantity);
            }
        }

        public Task<bool> HasConstituentsAsync(short indexIdentifier, CancellationToken cancellationToken) => Task.FromResult(HasConstituents);

        public Task<(IReadOnlyList<VeiCs2100Variant> Variants, IReadOnlyList<VeiCs2100Day> Days)> ReadAsync(
            string gameSlug,
            IReadOnlyList<string> itemClassKeys,
            DateOnly firstDate,
            DateOnly lastDate,
            CancellationToken cancellationToken)
        {
            LastGameSlug = gameSlug;
            LastClassKeys = itemClassKeys;
            LastFirstDate = firstDate;
            return Task.FromResult<(IReadOnlyList<VeiCs2100Variant>, IReadOnlyList<VeiCs2100Day>)>((variants, days));
        }
    }
}
