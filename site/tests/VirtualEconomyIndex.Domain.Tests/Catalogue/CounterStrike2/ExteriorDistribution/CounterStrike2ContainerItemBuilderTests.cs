using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue.CounterStrike2.ExteriorDistribution;

public sealed class CounterStrike2ContainerItemBuilderTests
{
    private const decimal StatTrakProbability = 0.1m;

    [Fact]
    public void A_vanilla_knife_is_StatTrak_one_time_in_ten()
    {
        var item = Build(Variant(1, null, false, 100m), Variant(2, null, true, 200m));

        Assert.Equal([new ContainerOutcome(1, 0.9m, 100m), new ContainerOutcome(2, 0.1m, 200m)], item!.Outcomes);
    }

    [Fact]
    public void An_item_without_StatTrak_variants_has_no_StatTrak_outcomes()
    {
        var item = Build(Variant(1, Exterior.FactoryNew, false, 100m), Variant(2, Exterior.FieldTested, false, 50m));

        Assert.Equal(5, item!.Outcomes.Count);
        Assert.InRange(item.Outcomes.Sum(outcome => outcome.Probability), 0.999m, 1.001m);
    }

    [Fact]
    public void An_item_with_StatTrak_variants_has_an_outcome_for_each_version()
    {
        var item = Build(Variant(1, Exterior.FieldTested, false, 50m), Variant(2, Exterior.FieldTested, true, 90m));

        Assert.Equal(10, item!.Outcomes.Count);
        var normal = item.Outcomes.Single(outcome => outcome.VariantIdentifier == 1);
        var statTrak = item.Outcomes.Single(outcome => outcome.VariantIdentifier == 2);
        Assert.InRange(normal.Probability / statTrak.Probability, 8.9m, 9.1m);
    }

    private static ContainerItem? Build(params CounterStrike2ContainerVariant[] variants) =>
        CounterStrike2ContainerItemBuilder.Build(7, null, null, variants, StatTrakProbability);

    private static CounterStrike2ContainerVariant Variant(int identifier, Exterior? exterior, bool isStatTrak, decimal price) =>
        new(identifier, GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(exterior, isStatTrak, false)), price);
}
