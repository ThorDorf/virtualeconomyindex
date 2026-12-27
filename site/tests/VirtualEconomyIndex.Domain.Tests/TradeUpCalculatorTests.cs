using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

namespace VirtualEconomyIndex.Domain.Tests;

/// <summary>The money and the odds of a trade-up contract, worked out by hand.</summary>
public sealed class TradeUpCalculatorTests
{
    private static readonly SteamMarketFeeRates SteamRates = new(5m, 10m);

    [Fact]
    public void FiveCovertSkinsShareTheirChanceBetweenTheCasesOfTheirCollections()
    {
        // Three of case A with two results, two of case B with one: 30%, 30% and 40%.
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", 0.1m, 2_000), 3), .. Enumerable.Repeat(Input("B", 0.1m, 1_000), 2)];
        List<TradeUpOutcomeCandidate> candidates =
        [
            Candidate("knife", "A", 0m, 1m, 20_000),
            new("plain-knife", "Plain knife", "A", null, null, new Dictionary<WearBand, long?>()) { HasNoExterior = true, ReferencePriceCentsWithoutExterior = 10_000 },
            Candidate("gloves", "B", 0m, 1m, 5_000),
        ];

        var result = TradeUpCalculator.Calculate(inputs, candidates, new TradeUpOptions(TradeUpValidator.CovertInputCount, true, false, SteamRates) { SellerFeePercent = 2m });

        Assert.Equal(8_000, result.CostCents);
        Assert.Equal([40m, 30m, 30m], result.Outcomes.Select(outcome => outcome.ProbabilityPercent));
        // 0.3 x 196.00 + 0.3 x 98.00 + 0.4 x 49.00 = 107.80
        Assert.Equal(10_780, result.ExpectedValueCents);
        Assert.Equal(60m, result.ChanceOfProfitPercent);
    }

    [Fact]
    public void TheSteamMarketPaysNoMoreThanItsHighestPriceAllows()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", 0.1m, 2_000), 5)];
        var options = new TradeUpOptions(TradeUpValidator.CovertInputCount, true, true, SteamRates) { SteamMaximumBuyerPriceCents = 180_000 };

        var result = TradeUpCalculator.Calculate(inputs, [Candidate("knife", "A", 0m, 1m, 500_000)], options);

        Assert.Equal(SteamMarketFeeCalculator.FromBuyerPrice(180_000, SteamRates).SellerReceivesCents, result.ExpectedValueCents);
    }

    [Fact]
    public void SouvenirSkinsGoInBesideNormalOnesAndFiveSkinsAreNoContractOfTen()
    {
        List<TradeUpInput> inputs = [.. Enumerable.Repeat(Input("A", 0.1m, 100), 4), Input("A", 0.1m, 100) with { IsSouvenir = true }];

        Assert.Empty(TradeUpValidator.Validate(inputs, new TradeUpOptions(5, true, false, SteamRates)));
        Assert.Equal([TradeUpValidationError.WrongInputCount], TradeUpValidator.Validate(inputs, new TradeUpOptions(10, true, false, SteamRates)));
    }

    [Fact]
    public void TheHighestFloatKeepsEveryResultInItsExterior()
    {
        // The result has the range 0 to 0.5: it stays Factory New while the mean is below 0.14. Four at 0.10 leave 0.30 for the
        // fifth, which is Minimal Wear itself and so ends at 0.15; all five together end just below 0.14.
        var options = new TradeUpOptions(5, true, false, SteamRates);
        List<TradeUpOutcomeCandidate> candidates = [Candidate("knife", "A", 0m, 0.5m, 1_000)];
        List<TradeUpInput> equal = [.. Enumerable.Repeat(Input("A", 0.1m, 100), 5)];
        List<TradeUpInput> mixed = [.. equal.Take(4), Input("A", 0.12m, 100)];

        Assert.Equal(0.139m, TradeUpCalculator.HighestFloatWithSameOutcomes(equal[0], equal, candidates, options));
        Assert.Equal(0.149m, TradeUpCalculator.HighestFloatWithSameOutcomes(mixed[4], mixed, candidates, options));
        Assert.Equal(WearBand.FactoryNew, TradeUpCalculator.Calculate([.. Enumerable.Repeat(Input("A", 0.139m, 100), 5)], candidates, options).Outcomes[0].WearBand);
        Assert.Equal(WearBand.MinimalWear, TradeUpCalculator.Calculate([.. Enumerable.Repeat(Input("A", 0.14m, 100), 5)], candidates, options).Outcomes[0].WearBand);
    }

    private static TradeUpInput Input(string collection, decimal floatValue, long priceCents) =>
        new($"skin-{collection}", collection, 6, false, false, floatValue, 0m, 1m, priceCents);

    private static TradeUpOutcomeCandidate Candidate(string key, string collection, decimal minimumFloat, decimal maximumFloat, long priceCents) =>
        new(key, key, collection, minimumFloat, maximumFloat, Enum.GetValues<WearBand>().ToDictionary(band => band, _ => (long?)priceCents));
}
