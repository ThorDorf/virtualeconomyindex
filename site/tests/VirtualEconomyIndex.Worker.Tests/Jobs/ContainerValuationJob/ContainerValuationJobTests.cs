using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob.ContainerValuationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ContainerValuationJob;

/// <summary>
/// The price, probability, cost and skip rules of <c>ContainerValuationJob</c> on a fake store (ING-034). The sample case has one
/// tier of probability 0.8 with items A and B and one of 0.2 with item C; every item has a float range inside Field-Tested, so
/// each has one exterior, and StatTrak is 10 percent. Normal and StatTrak prices: A 10 and 30, B 20 and 50, C 100 and 200.
/// Item values: A 0.9 × 10 + 0.1 × 30 = 12, B 0.9 × 20 + 0.1 × 50 = 23, C 0.9 × 100 + 0.1 × 200 = 110.
/// Expected value 0.8 × (12 + 23) ÷ 2 + 0.2 × 110 = 14 + 22 = 36. Cost: case 1.00 + key 2.00 = 3.00; return ratio 12.
/// </summary>
public sealed class ContainerValuationJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 30, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2027, 1, 1);

    private const int ContainerItem = 100;
    private const int KeyItem = 101;
    private const int ContainerVariant = 1000;
    private const int KeyVariant = 1010;

    [Fact]
    public void The_sample_case_has_the_hand_computed_value_cost_and_return_ratio()
    {
        var outcome = Build(new Scenario());

        var row = Assert.IsType<ContainerValuationRow>(outcome.Row);
        Assert.Equal(36.0000m, row.ExpectedValue);
        Assert.Equal(3.0000m, row.OpeningCost);
        Assert.Equal(12.0000m, row.ReturnRatio);
        Assert.Equal(1.0000m, row.PricedContentShare);
        Assert.Equal(Today, row.ValuationDate);
        Assert.Equal(Now, row.CalculatedAtUtc);
    }

    [Fact]
    public void A_close_seven_days_old_is_used_and_one_eight_days_old_is_not()
    {
        var seven = Build(new Scenario { ItemCReferencePrice = null, ItemCClose = (Today.AddDays(-7), 100m), ItemCStatTrakClose = (Today.AddDays(-7), 200m) });
        var eight = Build(new Scenario { ItemCReferencePrice = null, ItemCClose = (Today.AddDays(-8), 100m), ItemCStatTrakClose = (Today.AddDays(-8), 200m) });

        Assert.Equal(36.0000m, seven.Row!.ExpectedValue);
        Assert.Null(eight.Row);
        Assert.Equal(ContainerValuationSkipReason.BelowMinimumPricedShare, eight.SkipReason);
    }

    [Fact]
    public void A_reference_price_wins_over_a_newer_close()
    {
        var builder = new ContainerValuationBuilder(new ContainerValuationJobOptions());
        var variant = new ContainerValuationVariant(1, 1, null, 5m, Today, 9m);

        Assert.Equal(5m, builder.ResolvePrice(variant, Today));
    }

    [Fact]
    public void Under_ninety_percent_priced_writes_no_row()
    {
        // Item C unpriced: its rarity is 20 percent of the openings, so 80 percent is priced.
        var outcome = Build(new Scenario { ItemCReferencePrice = null, ItemCStatTrakPrice = null });

        Assert.Null(outcome.Row);
        Assert.Equal(ContainerValuationSkipReason.BelowMinimumPricedShare, outcome.SkipReason);
    }

    [Fact]
    public void A_lower_configured_minimum_lets_the_same_case_be_valued_and_redistributes_the_unpriced_item()
    {
        var outcome = Build(
            new Scenario { ItemCReferencePrice = null, ItemCStatTrakPrice = null },
            new ContainerValuationJobOptions { MinimumPricedSharePercent = 60m, MinimumPricedSharePercentPerRarity = 0m });

        // Tier 2 has no priced item, so its probability is lost: 0.8 × (12 + 23) ÷ 2 = 14.
        Assert.Equal(14.0000m, outcome.Row!.ExpectedValue);
        Assert.Equal(0.8000m, outcome.Row.PricedContentShare);
    }

    [Fact]
    public void A_rarity_without_prices_writes_no_row_even_when_enough_openings_are_priced()
    {
        var outcome = Build(
            new Scenario { ItemCReferencePrice = null, ItemCStatTrakPrice = null },
            new ContainerValuationJobOptions { MinimumPricedSharePercent = 60m });

        Assert.Null(outcome.Row);
        Assert.Equal(ContainerValuationSkipReason.BelowMinimumPricedShare, outcome.SkipReason);
    }

    [Fact]
    public void A_keyless_container_has_a_cost_equal_to_its_price()
    {
        var outcome = Build(new Scenario { RequiresKey = false });

        Assert.Equal(1.0000m, outcome.Row!.OpeningCost);
        Assert.Equal(36.0000m, outcome.Row.ExpectedValue);
        Assert.Equal(36.0000m, outcome.Row.ReturnRatio);
    }

    [Fact]
    public void A_key_costs_its_price_in_the_game_never_what_collectors_pay_for_an_old_one()
    {
        var gamePrice = new ContainerValuationJobOptions();

        Assert.Equal(3.4900m, Build(new Scenario(), gamePrice).Row!.OpeningCost);
        Assert.Equal(3.4900m, Build(new Scenario { KeyMarketPrice = null }, gamePrice).Row!.OpeningCost);
        Assert.Equal(3.4900m, Build(new Scenario { HasKeyItem = false }, gamePrice).Row!.OpeningCost);
    }

    [Fact]
    public void The_key_price_is_configuration()
    {
        var outcome = Build(new Scenario(), new ContainerValuationJobOptions { KeyPrice = 5m });

        Assert.Equal(6.0000m, outcome.Row!.OpeningCost);
        Assert.Equal(6.0000m, outcome.Row.ReturnRatio);
    }

    [Fact]
    public void A_container_without_a_reference_price_of_its_own_is_skipped_even_with_a_close()
    {
        var outcome = Build(new Scenario { ContainerReferencePrice = null, ContainerClose = (Today.AddDays(-1), 1m) });

        Assert.Null(outcome.Row);
        Assert.Equal(ContainerValuationSkipReason.NoReferencePrice, outcome.SkipReason);
    }

    [Fact]
    public void A_container_without_odds_is_skipped()
    {
        var outcome = Build(new Scenario { HasOdds = false });

        Assert.Null(outcome.Row);
        Assert.Equal(ContainerValuationSkipReason.NoOdds, outcome.SkipReason);
    }

    [Fact]
    public void A_container_without_contents_is_skipped()
    {
        var outcome = Build(new Scenario { HasContents = false });

        Assert.Null(outcome.Row);
        Assert.Equal(ContainerValuationSkipReason.NoContents, outcome.SkipReason);
    }

    [Fact]
    public void An_item_with_an_invalid_float_range_skips_its_container()
    {
        var outcome = Build(new Scenario { ItemCMinimumFloat = 0.5m, ItemCMaximumFloat = 0.5m });

        Assert.Null(outcome.Row);
        Assert.Equal(ContainerValuationSkipReason.InvalidFloatRange, outcome.SkipReason);
    }

    [Fact]
    public void An_item_without_exteriors_is_one_outcome_priced_by_its_standard_variant()
    {
        // Item C replaced by a knife-like item with one Standard variant priced 100: value 100, so the expected value is
        // 0.8 × 17.5 + 0.2 × 100 = 34 (A 12 and B 23 as in the class summary).
        var scenario = new Scenario { ItemCIsStandard = true };

        var outcome = Build(scenario);

        Assert.Equal(34.0000m, outcome.Row!.ExpectedValue);
        Assert.Equal(1.0000m, outcome.Row.PricedContentShare);
    }

    [Fact]
    public void A_container_without_attributes_has_no_StatTrak_and_needs_a_key_when_it_has_a_key_item()
    {
        var outcome = Build(new Scenario { OmitContainerAttributes = true });

        // Without StatTrak: A 10, B 20, C 100: 0.8 × 15 + 0.2 × 100 = 32. Cost 3.
        Assert.Equal(32.0000m, outcome.Row!.ExpectedValue);
        Assert.Equal(3.0000m, outcome.Row.OpeningCost);
    }

    [Fact]
    public async Task The_job_writes_the_valued_rows_logs_the_counts_and_reads_closes_back_to_the_configured_age()
    {
        var input = new Scenario().ToInput();
        var skipped = new Scenario { ContainerReferencePrice = null }.ToInput();
        var combined = new ContainerValuationInput(
            [.. input.Containers, .. skipped.Containers.Select(container => container with { ContainerIdentifier = 2, ItemIdentifier = 200, VariantIdentifier = 2000 })],
            [.. input.Contents, .. skipped.Contents.Select(content => content with { ContainerIdentifier = 2 })],
            [.. input.RarityOdds, .. skipped.RarityOdds.Select(odds => odds with { ContainerIdentifier = 2 })],
            [.. input.Variants, new ContainerValuationVariant(2000, 200, null, null, null, null)]);
        var store = new FakeContainerValuationStore(combined);
        var job = new Job(
            store,
            Options.Create(new ContainerValuationJobOptions()),
            new FakeTimeProvider(Now),
            NullLogger<Job>.Instance);

        var result = await job.RunStepAsync(new JobStepContext(1, Now, Now.AddMinutes(1), Now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(1, result.ProcessedCount);
        Assert.Equal("Valued 1 containers; skipped 1 for missing prices.", result.Summary);
        Assert.Equal([Today.AddDays(-7)], store.OldestCloseDates);
        Assert.Equal([1], store.Upserts.Single().Select(row => row.ContainerIdentifier));
    }

    private static ContainerValuationOutcome Build(Scenario scenario, ContainerValuationJobOptions? options = null) =>
        Assert.Single(new ContainerValuationBuilder(options ?? new ContainerValuationJobOptions { KeyPrice = 2.00m }).Build(scenario.ToInput(), Today, Now));

    /// <summary>The variables of the sample case; the defaults are the hand-computed case of the class summary.</summary>
    private sealed class Scenario
    {
        private static readonly string NormalAttributes = GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(Exterior.FieldTested, false, false));
        private static readonly string StatTrakAttributes = GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(Exterior.FieldTested, true, false));

        public decimal? ContainerReferencePrice { get; init; } = 1.00m;

        public (DateOnly Date, decimal Price)? ContainerClose { get; init; }

        public bool HasKeyItem { get; init; } = true;

        /// <summary>What collectors pay for an old key that can still be traded; the case is opened with one from the game.</summary>
        public decimal? KeyMarketPrice { get; init; } = 26.98m;

        public bool RequiresKey { get; init; } = true;

        public bool OmitContainerAttributes { get; init; }

        public bool HasOdds { get; init; } = true;

        public bool HasContents { get; init; } = true;

        public decimal? ItemCReferencePrice { get; init; } = 100m;

        public decimal? ItemCStatTrakPrice { get; init; } = 200m;

        public (DateOnly Date, decimal Price)? ItemCClose { get; init; }

        public (DateOnly Date, decimal Price)? ItemCStatTrakClose { get; init; }

        public bool ItemCIsStandard { get; init; }

        public decimal ItemCMinimumFloat { get; init; } = 0.15m;

        public decimal ItemCMaximumFloat { get; init; } = 0.38m;

        public ContainerValuationInput ToInput()
        {
            var containerAttributes = OmitContainerAttributes
                ? null
                : GameAttributeSerializer.Serialize(new CounterStrike2ContainerAttributes(0.10m, RequiresKey));
            var containers = new List<ContainerValuationContainer>
            {
                new(1, ContainerItem, ContainerVariant, HasKeyItem ? KeyItem : null, containerAttributes),
            };
            var withinFieldTested = GameAttributeSerializer.Serialize(new CounterStrike2ItemAttributes(null, null, 0.15m, 0.38m));
            var itemCAttributes = GameAttributeSerializer.Serialize(new CounterStrike2ItemAttributes(null, null, ItemCMinimumFloat, ItemCMaximumFloat));
            var contents = HasContents
                ?
                [
                    new ContainerValuationContent(1, 1, 1, null, withinFieldTested),
                    new ContainerValuationContent(1, 2, 1, null, withinFieldTested),
                    new ContainerValuationContent(1, 3, 2, null, itemCAttributes),
                ]
                : new List<ContainerValuationContent>();
            var odds = HasOdds
                ?
                [
                    new ContainerValuationRarityOdds(1, 1, 0.8m),
                    new ContainerValuationRarityOdds(1, 2, 0.2m),
                ]
                : new List<ContainerValuationRarityOdds>();

            var variants = new List<ContainerValuationVariant>
            {
                new(ContainerVariant, ContainerItem, null, ContainerReferencePrice, ContainerClose?.Date, ContainerClose?.Price),
                new(KeyVariant, KeyItem, null, KeyMarketPrice, null, null),
                new(11, 1, NormalAttributes, 10m, null, null),
                new(12, 1, StatTrakAttributes, 30m, null, null),
                new(21, 2, NormalAttributes, 20m, null, null),
                new(22, 2, StatTrakAttributes, 50m, null, null),
            };
            if (ItemCIsStandard)
            {
                variants.Add(new(31, 3, GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(null, false, false)), ItemCReferencePrice, null, null));
            }
            else
            {
                variants.Add(new(31, 3, NormalAttributes, ItemCReferencePrice, ItemCClose?.Date, ItemCClose?.Price));
                variants.Add(new(32, 3, StatTrakAttributes, ItemCStatTrakPrice, ItemCStatTrakClose?.Date, ItemCStatTrakClose?.Price));
            }

            return new ContainerValuationInput(containers, contents, odds, variants);
        }
    }
}
