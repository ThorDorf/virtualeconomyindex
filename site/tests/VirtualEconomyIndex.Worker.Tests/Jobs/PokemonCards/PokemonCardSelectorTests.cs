using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Worker.Jobs.PokemonCardsCatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.PokemonCards;

public sealed class PokemonCardSelectorTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);
    private static readonly HashSet<string> Nothing = [];

    [Fact]
    public void TheMostValuableCardsOfEverySetAreFollowedNewestSetFirst()
    {
        var items = PokemonCardSelector.Select([.. CreateSet(1, "Old", 1999, 5, 4, 3, 2), .. CreateSet(2, "New", 2025, 10, 30, 20)], Nothing, Today, CreateOptions());

        Assert.Equal(["Card 21 21/99 New", "Card 22 22/99 New", "Card 10 10/99 Old", "Card 11 11/99 Old"], items.Select(item => item.Name));
        Assert.Equal(["New", "New", "Old", "Old"], items.Select(item => item.CategoryName));
    }

    [Fact]
    public void ASetWithTooFewValuableCardsOrJustReleasedWaits()
    {
        TcgCsvCard[] cards = [.. CreateSet(1, "Cheap", 1999, 5, 1, 1), .. CreateSet(2, "Fresh", 2026, 50, 40).Select(card => card with { SetReleasedOn = Today.AddDays(-6) })];

        Assert.Empty(PokemonCardSelector.Select(cards, Nothing, Today, CreateOptions()));
        Assert.Equal(2, PokemonCardSelector.Select(cards, Nothing, Today.AddDays(1), CreateOptions()).Count);
    }

    [Fact]
    public void AFollowedCardStaysWhenOthersPassItAndTheNewMostValuableOneIsAdded()
    {
        var items = PokemonCardSelector.Select(CreateSet(1, "Old", 1999, 50, 40, 1), new HashSet<string> { "12", "10" }, Today, CreateOptions());

        Assert.Equal(["10", "11", "12"], items.Select(item => item.SourceKey));
    }

    [Fact]
    public void TheMainFinishIsTheFirstVariantAndDecidesTheRank()
    {
        var card = CreateSet(1, "Old", 1999, 10)[0] with
        {
            Prices = [new TcgCsvPrice(10, "1st Edition Holofoil", 900m), new TcgCsvPrice(10, "Some New Finish", 5m), new TcgCsvPrice(10, "Unlimited Holofoil", 40m)],
        };

        var item = PokemonCardSelector.Select([card, CreateSet(1, "Old", 1999, 0, 50)[1]], Nothing, Today, CreateOptions())[1];

        Assert.Equal(["Unlimited Holofoil", "1st Edition Holofoil", "Some New Finish"], item.Variants.Select(variant => variant.Label));
        Assert.Equal("10:Unlimited Holofoil", item.Variants[0].ExternalItemIdentifier);
    }

    private static PokemonCardsCatalogueImportJobOptions CreateOptions() => new()
    {
        MaximumCardsPerSet = 2,
        MinimumCardsPerSet = 2,
        MinimumPriceUnitedStatesDollars = 3m,
        DaysAfterRelease = 7,
        FinishOrder = ["Normal", "Unlimited Holofoil", "1st Edition Holofoil"],
    };

    private static List<TcgCsvCard> CreateSet(int set, string name, int year, params int[] prices) =>
        [.. prices.Select((price, position) => (Identifier: (set * 10) + position, Price: price)).Select(entry => new TcgCsvCard(
            entry.Identifier,
            set,
            name,
            new DateOnly(year, 1, 1),
            $"Card {entry.Identifier}",
            $"{entry.Identifier}/99",
            "Rare",
            null,
            [new TcgCsvPrice(entry.Identifier, "Normal", entry.Price)]))];
}
