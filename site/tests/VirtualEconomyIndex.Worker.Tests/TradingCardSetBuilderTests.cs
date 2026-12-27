using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests;

public sealed class TradingCardSetBuilderTests
{
    private static readonly DateOnly ReleaseDay = new(2026, 1, 30);

    /// <summary>A number counts once, at the price of its plain card, while every version counts in the price of the master set.</summary>
    [Fact]
    public void OneCardPerNumberAtItsPlainPrice()
    {
        TcgCsvCard[] cards =
        [
            Card(3, "Pikachu ex", "276/217", ("Holofoil", 545.13m)),
            Card(2, "Erika's Oddish (Poke Ball)", "001/217", ("Reverse Holofoil", 0.25m)),
            Card(1, "Erika's Oddish", "001/217", ("Reverse Holofoil", 0.20m), ("Normal", 0.14m)),
            Card(4, "Surfer", "002/217"),
            Card(7, "Pikachu (World Championships) [Staff]", "276/217", ("Holofoil", 10m)),
            Card(5, "Elite Trainer Box", string.Empty, ("Normal", 90m)) with { IsSealed = true },
            Card(6, "Charizard", "004/102", ("Holofoil", 1000m)) with { SetName = "Base Set", SetReleasedOn = new DateOnly(1999, 1, 9) },
        ];

        var set = Assert.Single(TradingCardSetBuilder.Build(cards, ReleaseDay, ["Normal", "Holofoil", "Reverse Holofoil"], DateTime.UnixEpoch)).Value;

        Assert.Equal(
            [new(1, "Erika's Oddish", "001/217", 0.14m), new(4, "Surfer", "002/217", null), new(3, "Pikachu ex", "276/217", 545.13m), new(7, "Pikachu (World Championships) [Staff]", "276/217", 10m)],
            GameAttributeSerializer.Deserialize<List<TradingCardSetCard>>(set.Cards)!);
        Assert.Equal(555.72m, set.EveryVersionPrice);
        Assert.Equal(5, set.VersionCount);
        Assert.Equal(555.27m, set.TotalPrice);
        Assert.Equal(3, set.TopProductIdentifier);
    }

    private static TcgCsvCard Card(int product, string name, string number, params (string Finish, decimal Price)[] prices) =>
        new(product, 1, "Ascended Heroes", ReleaseDay, name, number, null, null, [.. prices.Select(price => new TcgCsvPrice(product, price.Finish, price.Price))]);
}
