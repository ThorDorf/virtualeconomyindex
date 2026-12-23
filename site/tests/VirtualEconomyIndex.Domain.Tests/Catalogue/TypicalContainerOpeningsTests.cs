using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class TypicalContainerOpeningsTests
{
    private static ContainerItem Item(int identifier, params (decimal Probability, decimal? Price)[] outcomes) =>
        new(identifier, null, [.. outcomes.Select((outcome, index) => new ContainerOutcome((identifier * 10) + index, outcome.Probability, outcome.Price))]);

    [Fact]
    public void OpeningsAreDividedByChanceAndTakenFromCheapToDear()
    {
        ContainerTier[] tiers =
        [
            new(0.7992m, [Item(1, (0.5m, 1m), (0.5m, 3m)), Item(2, (0.5m, 2m), (0.5m, null))]),
            new(0.1982m, [Item(3, (1m, 10m))]),
            new(0.0026m, [Item(4, (1m, 500m))]),
        ];

        var finds = TypicalContainerOpenings.Find(tiers, 100);

        Assert.Equal([80, 20, 0], finds.Select(tier => tier.Count));
        // Item 2 only sells in one version, so that one counts for all of its half.
        Assert.Equal((20 * 1m) + (40 * 2m) + (20 * 3m), finds[0].Sum(find => find.Price));
        Assert.Equal(3m, finds[0][0].Price);
    }

    [Fact]
    public void TheMedianIsTheMiddleFind()
    {
        Assert.Equal(40m, TypicalContainerOpenings.Median(new(0.0026m, [Item(1, (1m, 900m)), Item(2, (1m, 40m)), Item(3, (1m, 30m))]))?.Price);
        Assert.Null(TypicalContainerOpenings.Median(new(0.0026m, [Item(1, (1m, null))])));
    }
}
