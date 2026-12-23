using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

namespace VirtualEconomyIndex.Domain.Tests.Calculators.TradeUpContract;

public sealed class TradeUpContractCalculatorTests
{
    private const int CovertRank = 6;
    private const int ClassifiedRank = 5;
    private const int RestrictedRank = 4;

    private static TradeUpOptions Options(bool normalise = false, bool steamFee = false) =>
        new(CovertRank, normalise, steamFee, SteamMarketFeeRates.Default);

    private static TradeUpInput Input(
        string collection,
        decimal floatValue = 0.12m,
        long price = 180,
        int rarity = RestrictedRank,
        bool statTrak = false,
        bool souvenir = false,
        decimal minimum = 0.00m,
        decimal maximum = 1.00m,
        string? variant = null) =>
        new(variant ?? $"{collection}-input", collection, rarity, statTrak, souvenir, floatValue, minimum, maximum, price);

    private static TradeUpOutcomeCandidate Candidate(
        string name, string collection, long? price, decimal minimum = 0.00m, decimal maximum = 0.80m) =>
        new(name.ToLowerInvariant(), name, collection, minimum, maximum, AllWearBands(price));

    private static Dictionary<WearBand, long?> AllWearBands(long? price) =>
        Enum.GetValues<WearBand>().ToDictionary(wearBand => wearBand, _ => price);

    private static List<TradeUpInput> WorkedExampleInputs() =>
    [
        .. Enumerable.Repeat(Input("A"), 7),
        .. Enumerable.Repeat(Input("B"), 3),
    ];

    private static List<TradeUpOutcomeCandidate> WorkedExampleCandidates() =>
    [
        Candidate("Alpha One", "A", 3000),
        Candidate("Alpha Two", "A", 1200),
        Candidate("Beta One", "B", 4000),
        Candidate("Beta Two", "B", 800),
        Candidate("Beta Three", "B", 500),
    ];

    [Fact]
    public void Worked_example_of_the_specification()
    {
        TradeUpResult result = TradeUpCalculator.Calculate(WorkedExampleInputs(), WorkedExampleCandidates(), Options());

        Assert.Equal([35m, 35m, 10m, 10m, 10m], result.Outcomes.Select(outcome => outcome.ProbabilityPercent));
        Assert.Equal(["Alpha One", "Alpha Two", "Beta One", "Beta Three", "Beta Two"], result.Outcomes.Select(outcome => outcome.Name));
        Assert.All(result.Outcomes, outcome =>
        {
            Assert.Equal(0.0960m, outcome.OutputFloat);
            Assert.Equal(WearBand.MinimalWear, outcome.WearBand);
        });
        Assert.Equal(0.12m, result.MeanFloat);
        Assert.Equal(2000, result.ExpectedValueCents);
        Assert.Equal(1800, result.CostCents);
        Assert.Equal(200, result.ProfitCents);
        Assert.Equal(11.1m, Math.Round(result.ReturnOnInvestmentPercent!.Value, 1, MidpointRounding.AwayFromZero));
        Assert.Equal(45m, result.ChanceOfProfitPercent);
        Assert.Equal(0, result.UnpricedOutcomeCount);
    }

    [Theory]
    [InlineData(new[] { 10 }, new[] { 1 })]
    [InlineData(new[] { 10 }, new[] { 3 })]
    [InlineData(new[] { 7, 3 }, new[] { 2, 3 })]
    [InlineData(new[] { 1, 9 }, new[] { 3, 7 })]
    [InlineData(new[] { 3, 3, 4 }, new[] { 3, 6, 7 })]
    [InlineData(new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
    public void Probabilities_always_sum_to_100(int[] inputCounts, int[] candidateCounts)
    {
        List<TradeUpInput> inputs = [];
        List<TradeUpOutcomeCandidate> candidates = [];
        for (int collectionIndex = 0; collectionIndex < inputCounts.Length; collectionIndex++)
        {
            string collection = $"C{collectionIndex}";
            inputs.AddRange(Enumerable.Repeat(Input(collection), inputCounts[collectionIndex]));
            for (int candidateIndex = 0; candidateIndex < candidateCounts[collectionIndex]; candidateIndex++)
            {
                candidates.Add(Candidate($"{collection} Item {candidateIndex}", collection, 100));
            }
        }

        TradeUpResult result = TradeUpCalculator.Calculate(inputs, candidates, Options());

        Assert.Equal(candidateCounts.Sum(), result.Outcomes.Count);
        Assert.Equal(100m, Math.Round(result.Outcomes.Sum(outcome => outcome.ProbabilityPercent), 20));
        Assert.Equal(100, result.ExpectedValueCents);
    }

    [Fact]
    public void Probability_of_one_input_out_of_three_candidates_is_unrounded()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A"), 9), Input("B")];
        List<TradeUpOutcomeCandidate> candidates =
        [
            Candidate("A Item", "A", 100),
            Candidate("B Item 1", "B", 100),
            Candidate("B Item 2", "B", 100),
            Candidate("B Item 3", "B", 100),
        ];

        TradeUpResult result = TradeUpCalculator.Calculate(inputs, candidates, Options());

        Assert.Equal(90m, result.Outcomes[0].ProbabilityPercent);
        Assert.Equal(3.3333m, Math.Round(result.Outcomes[1].ProbabilityPercent, 4));
    }

    [Fact]
    public void Expected_value_is_exact_before_rounding_half_up()
    {
        // One input from B gives each of its three candidates a probability of 1/30, which has no exact decimal form;
        // 15 cents × 1/30 is exactly half a cent and must round up.
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", price: 1), 9), Input("B", price: 1)];
        List<TradeUpOutcomeCandidate> candidates =
        [
            Candidate("A Item", "A", 0),
            Candidate("B Item 1", "B", 15),
            Candidate("B Item 2", "B", 0),
            Candidate("B Item 3", "B", 0),
        ];

        TradeUpResult result = TradeUpCalculator.Calculate(inputs, candidates, Options());

        Assert.Equal(1, result.ExpectedValueCents);
    }

    [Fact]
    public void An_output_float_on_a_boundary_is_not_pushed_below_it_by_division()
    {
        // 0.1 ÷ 0.3 × 0.21 is exactly 0.07, but a decimal division gives 0.0699…9.
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", floatValue: 0.1m, maximum: 0.3m), 10)];
        List<TradeUpOutcomeCandidate> candidates = [Candidate("Alpha", "A", 1000, maximum: 0.21m)];

        TradeUpResult result = TradeUpCalculator.Calculate(inputs, candidates, Options(normalise: true));

        Assert.Equal(WearBand.MinimalWear, result.Outcomes[0].WearBand);
    }

    [Fact]
    public void Normalised_formula_gives_a_different_output_float_than_the_plain_formula()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", floatValue: 0.12m, minimum: 0.06m, maximum: 0.80m), 10)];
        List<TradeUpOutcomeCandidate> candidates = [Candidate("Alpha", "A", 1000)];

        TradeUpResult plain = TradeUpCalculator.Calculate(inputs, candidates, Options(normalise: false));
        TradeUpResult normalised = TradeUpCalculator.Calculate(inputs, candidates, Options(normalise: true));

        Assert.Equal(0.0960m, plain.Outcomes[0].OutputFloat);

        // (0.12 − 0.06) ÷ (0.80 − 0.06) = 0.0810810…; × 0.80 = 0.0648648…, Factory New.
        Assert.Equal(0.081081m, Math.Round(normalised.MeanFloat, 6));
        Assert.Equal(0.064865m, Math.Round(normalised.Outcomes[0].OutputFloat!.Value, 6));
        Assert.Equal(WearBand.FactoryNew, normalised.Outcomes[0].WearBand);
        Assert.NotEqual(plain.Outcomes[0].OutputFloat, normalised.Outcomes[0].OutputFloat);
    }

    [Fact]
    public void Output_float_uses_each_candidate_range_and_the_price_of_its_exterior()
    {
        Dictionary<WearBand, long?> prices = new()
        {
            [WearBand.FactoryNew] = 900,
            [WearBand.MinimalWear] = 500,
            [WearBand.FieldTested] = 300,
        };
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", floatValue: 0.20m), 10)];
        List<TradeUpOutcomeCandidate> candidates = [new("alpha", "Alpha", "A", 0.10m, 0.60m, prices)];

        TradeUpResult result = TradeUpCalculator.Calculate(inputs, candidates, Options());

        Assert.Equal(0.2000m, result.Outcomes[0].OutputFloat);
        Assert.Equal(WearBand.FieldTested, result.Outcomes[0].WearBand);
        Assert.Equal(300, result.Outcomes[0].PriceCents);
    }

    [Fact]
    public void A_candidate_without_a_float_range_keeps_its_chance_and_has_no_price()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A"), 10)];
        List<TradeUpOutcomeCandidate> candidates =
        [
            Candidate("Alpha", "A", 1000),
            Candidate("Beta", "A", 1000) with { MinimumFloat = null, MaximumFloat = null },
        ];

        TradeUpResult result = TradeUpCalculator.Calculate(inputs, candidates, Options(steamFee: false));

        Assert.All(result.Outcomes, outcome => Assert.Equal(50m, outcome.ProbabilityPercent));
        Assert.Equal((null, null, null), (result.Outcomes[1].OutputFloat, result.Outcomes[1].WearBand, result.Outcomes[1].PriceCents));
        Assert.Equal(1000, result.Outcomes[0].PriceCents);
        Assert.Equal(1, result.UnpricedOutcomeCount);
        Assert.Null(result.ExpectedValueCents);
    }

    [Fact]
    public void Steam_fee_toggle_turns_a_price_of_100_into_88()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", price: 10), 10)];
        List<TradeUpOutcomeCandidate> candidates = [Candidate("Alpha", "A", 100)];

        TradeUpResult withoutFee = TradeUpCalculator.Calculate(inputs, candidates, Options(steamFee: false));
        TradeUpResult withFee = TradeUpCalculator.Calculate(inputs, candidates, Options(steamFee: true));

        Assert.Equal(100, withoutFee.Outcomes[0].PriceCents);
        Assert.Equal(88, withFee.Outcomes[0].PriceCents);
        Assert.Equal(88, withFee.ExpectedValueCents);
        Assert.Equal(-12, withFee.ProfitCents);
        Assert.Equal(0m, withFee.ChanceOfProfitPercent);
    }

    [Theory]
    [InlineData(0L, 0L)]
    [InlineData(2L, 0L)]
    [InlineData(3L, 1L)]
    [InlineData(45L, 39L)]
    public void Steam_fee_toggle_sets_prices_below_the_Steam_minimum_to_zero(long price, long expected)
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", price: 10), 10)];
        List<TradeUpOutcomeCandidate> candidates = [Candidate("Alpha", "A", price)];

        TradeUpResult result = TradeUpCalculator.Calculate(inputs, candidates, Options(steamFee: true));

        Assert.Equal(expected, result.Outcomes[0].PriceCents);
    }

    [Fact]
    public void One_unpriced_outcome_gives_no_expected_value()
    {
        List<TradeUpOutcomeCandidate> candidates = WorkedExampleCandidates();
        candidates[3] = Candidate("Beta Two", "B", null);

        TradeUpResult result = TradeUpCalculator.Calculate(WorkedExampleInputs(), candidates, Options(steamFee: true));

        Assert.Null(result.ExpectedValueCents);
        Assert.Null(result.ProfitCents);
        Assert.Null(result.ReturnOnInvestmentPercent);
        Assert.Null(result.ChanceOfProfitPercent);
        Assert.Equal(1, result.UnpricedOutcomeCount);
        Assert.Equal(1800, result.CostCents);
        Assert.Null(result.Outcomes.Single(outcome => outcome.Name == "Beta Two").PriceCents);
    }

    [Fact]
    public void A_missing_exterior_price_counts_as_unpriced()
    {
        Dictionary<WearBand, long?> prices = new() { [WearBand.FactoryNew] = 900 };
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A"), 10)];
        List<TradeUpOutcomeCandidate> candidates = [new("alpha", "Alpha", "A", 0.00m, 0.80m, prices)];

        TradeUpResult result = TradeUpCalculator.Calculate(inputs, candidates, Options());

        Assert.Null(result.Outcomes[0].PriceCents);
        Assert.Null(result.ExpectedValueCents);
        Assert.Equal(1, result.UnpricedOutcomeCount);
    }

    [Fact]
    public void Candidates_of_other_collections_are_ignored()
    {
        List<TradeUpOutcomeCandidate> candidates = [.. WorkedExampleCandidates(), Candidate("Gamma", "C", 99999)];

        TradeUpResult result = TradeUpCalculator.Calculate(WorkedExampleInputs(), candidates, Options());

        Assert.Equal(5, result.Outcomes.Count);
        Assert.DoesNotContain(result.Outcomes, outcome => outcome.CollectionKey == "C");
        Assert.Equal(2000, result.ExpectedValueCents);
    }

    [Fact]
    public void A_valid_contract_has_no_validation_errors()
    {
        Assert.Empty(TradeUpValidator.Validate(WorkedExampleInputs(), Options()));
        Assert.Empty(TradeUpValidator.Validate(WorkedExampleInputs(), WorkedExampleCandidates(), Options()));
    }

    public static TheoryData<string, TradeUpValidationError> FailingInputSets() => new()
    {
        { "nine inputs", TradeUpValidationError.NotTenInputs },
        { "eleven inputs", TradeUpValidationError.NotTenInputs },
        { "mixed rarity", TradeUpValidationError.MixedRarity },
        { "mixed StatTrak", TradeUpValidationError.MixedStatTrak },
        { "souvenir", TradeUpValidationError.SouvenirNotAllowed },
        { "covert", TradeUpValidationError.CovertNotSupported },
        { "float above maximum", TradeUpValidationError.FloatOutsideRange },
        { "float below minimum", TradeUpValidationError.FloatOutsideRange },
        { "invalid range", TradeUpValidationError.FloatOutsideRange },
        { "collection without candidates", TradeUpValidationError.NoOutcomes },
    };

    [Theory]
    [MemberData(nameof(FailingInputSets))]
    public void Each_validation_error_is_produced_by_one_failing_input_set(string inputSet, TradeUpValidationError expected)
    {
        List<TradeUpInput> inputs = WorkedExampleInputs();
        List<TradeUpOutcomeCandidate> candidates = WorkedExampleCandidates();

        switch (inputSet)
        {
            case "nine inputs":
                inputs.RemoveAt(0);
                break;
            case "eleven inputs":
                inputs.Add(Input("A"));
                break;
            case "mixed rarity":
                inputs[0] = Input("A", rarity: RestrictedRank - 1);
                break;
            case "mixed StatTrak":
                inputs[0] = Input("A", statTrak: true);
                break;
            case "souvenir":
                inputs = [.. inputs.Select(input => input with { IsSouvenir = true })];
                break;
            case "covert":
                inputs = [.. inputs.Select(input => input with { RarityRank = CovertRank })];
                break;
            case "float above maximum":
                inputs[0] = Input("A", floatValue: 0.50m, minimum: 0.00m, maximum: 0.45m);
                break;
            case "float below minimum":
                inputs[0] = Input("A", floatValue: 0.05m, minimum: 0.06m, maximum: 0.80m);
                break;
            case "invalid range":
                inputs[0] = Input("A", floatValue: 0.50m, minimum: 0.50m, maximum: 0.50m);
                break;
            case "collection without candidates":
                inputs[0] = Input("C");
                break;
        }

        IReadOnlyList<TradeUpValidationError> errors = TradeUpValidator.Validate(inputs, candidates, Options());

        Assert.Equal([expected], errors);
        Assert.Throws<ArgumentOutOfRangeException>(() => TradeUpCalculator.Calculate(inputs, candidates, Options()));
    }

    [Fact]
    public void Validation_without_candidates_never_reports_no_outcomes()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("Unknown"), 10)];

        Assert.Empty(TradeUpValidator.Validate(inputs, Options()));
        Assert.Equal([TradeUpValidationError.NoOutcomes], TradeUpValidator.Validate(inputs, [], Options()));
    }

    [Fact]
    public void Several_violations_are_each_reported_once_in_enumeration_order()
    {
        List<TradeUpInput> inputs =
        [
            Input("A", rarity: ClassifiedRank, souvenir: true),
            Input("A", rarity: CovertRank, statTrak: true, souvenir: true),
            Input("A", floatValue: 0.90m, maximum: 0.80m),
        ];

        IReadOnlyList<TradeUpValidationError> errors = TradeUpValidator.Validate(inputs, Options());

        Assert.Equal(
            [
                TradeUpValidationError.NotTenInputs,
                TradeUpValidationError.MixedRarity,
                TradeUpValidationError.MixedStatTrak,
                TradeUpValidationError.SouvenirNotAllowed,
                TradeUpValidationError.CovertNotSupported,
                TradeUpValidationError.FloatOutsideRange,
            ],
            errors);
    }

    [Fact]
    public void A_StatTrak_contract_is_valid()
    {
        List<TradeUpInput> inputs = [.. WorkedExampleInputs().Select(input => input with { IsStatTrak = true })];

        Assert.Empty(TradeUpValidator.Validate(inputs, WorkedExampleCandidates(), Options()));
    }

    [Fact]
    public void An_input_price_below_one_cent_throws()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", price: 0), 10)];

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TradeUpCalculator.Calculate(inputs, WorkedExampleCandidates(), Options()));
    }

    [Fact]
    public void A_negative_reference_price_throws()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A"), 10)];

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TradeUpCalculator.Calculate(inputs, [Candidate("Alpha", "A", -1)], Options()));
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => TradeUpValidator.Validate(null!, Options()));
        Assert.Throws<ArgumentNullException>(() => TradeUpValidator.Validate(WorkedExampleInputs(), null!));
        Assert.Throws<ArgumentNullException>(() => TradeUpValidator.Validate(WorkedExampleInputs(), null!, Options()));
    }
}
