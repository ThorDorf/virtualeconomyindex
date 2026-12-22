using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.CaseExpectedValue;

public sealed class CaseExpectedValueCalculationTests
{
    private static readonly CounterStrike2ContainerAttributes Attributes = new(0.10m, true);

    [Fact]
    public void The_published_worked_example_gives_its_numbers()
    {
        var container = Container(
            Tier(0.7992m, Item(1, 0.40m)),
            Tier(0.1598m, Item(2, 2.10m)),
            Tier(0.0320m, Item(3, 9.50m)),
            Tier(0.0064m, Item(4, 48m)),
            Tier(0.0026m, Item(5, 620m)));

        var result = CaseExpectedValueCalculation.Calculate(container, Attributes, 0.90m + 2.49m, 0.9m, 0.5m)!;

        Assert.Equal(3.39m, result.Cost);
        Assert.Equal(2.88m, Math.Round(result.ExpectedValue!.Value, 2));
        Assert.Equal(-15.1m, Math.Round(result.ReturnOnInvestment!.Value * 100m, 1));
    }

    [Fact]
    public void An_item_with_exteriors_is_weighed_by_its_float_range()
    {
        // From 0.00 to 0.07 only Factory New exists: 90 percent without and 10 percent with StatTrak.
        var item = Item(1, null) with
        {
            AttributesJson = GameAttributeSerializer.Serialize(new { minimumFloat = 0.00m, maximumFloat = 0.07m }),
            Variants =
            [
                Variant(1, new CounterStrike2VariantAttributes(Exterior.FactoryNew, false, false), 10m),
                Variant(2, new CounterStrike2VariantAttributes(Exterior.FactoryNew, true, false), 30m),
                Variant(3, new CounterStrike2VariantAttributes(Exterior.FactoryNew, false, true), 9_999m),
            ],
        };

        var result = CaseExpectedValueCalculation.Calculate(Container(Tier(1m, item)), Attributes, 1m, 0.9m, 0.5m)!;

        Assert.Equal(12m, Math.Round(result.ExpectedValue!.Value, 4));
    }

    [Fact]
    public void Gloves_without_StatTrak_are_fully_priced_and_a_vanilla_knife_is_weighed_by_the_StatTrak_chance()
    {
        var gloves = Item(1, null) with
        {
            AttributesJson = GameAttributeSerializer.Serialize(new { minimumFloat = 0.00m, maximumFloat = 0.07m }),
            Variants = [Variant(1, new CounterStrike2VariantAttributes(Exterior.FactoryNew, false, false), 10m)],
        };
        var knife = Item(2, null) with
        {
            Variants = [Variant(2, new CounterStrike2VariantAttributes(null, false, false), 100m), Variant(3, new CounterStrike2VariantAttributes(null, true, false), 200m)],
        };

        var result = CaseExpectedValueCalculation.Calculate(Container(Tier(1m, gloves, knife)), Attributes, 1m, 0.9m, 0.5m)!;

        Assert.Equal(1m, result.PricedContentShare);
        Assert.Equal([10m, 110m], result.Contributions.Select(contribution => contribution.Value));
    }

    [Fact]
    public void Too_few_prices_give_no_expected_value()
    {
        var result = CaseExpectedValueCalculation.Calculate(Container(Tier(1m, Item(1, 5m), Item(2, null))), Attributes, 1m, 0.9m, 0.5m)!;

        Assert.Null(result.ExpectedValue);
    }

    [Fact]
    public void A_container_without_odds_gives_no_result() =>
        Assert.Null(CaseExpectedValueCalculation.Calculate(Container(Tier(null, Item(1, 5m))), Attributes, 1m, 0.9m, 0.5m));

    private static ContainerPageReadModel Container(params ContainerPageTierReadModel[] tiers) => new(
        new ContainerPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
        new ContainerPageContainerReadModel(1, ContainerType.Case, null, 1, "Test Case", "test-case", null, null, null, ItemStatus.Active),
        IndexState.Indexable,
        null,
        null,
        tiers,
        null,
        [],
        []);

    private static ContainerPageTierReadModel Tier(decimal? probability, params ContainerPageItemReadModel[] items) =>
        new("rarity", "Rarity", "000000", probability, items);

    private static ContainerPageItemReadModel Item(int identifier, decimal? price) =>
        new(identifier, "Item", "item", null, null, false, null, null, null, [Variant(identifier, new CounterStrike2VariantAttributes(null, false, false), price)]);

    private static ContainerPageVariantReadModel Variant(int identifier, CounterStrike2VariantAttributes attributes, decimal? price) =>
        new(identifier, "Variant", GameAttributeSerializer.Serialize(attributes), price);
}
