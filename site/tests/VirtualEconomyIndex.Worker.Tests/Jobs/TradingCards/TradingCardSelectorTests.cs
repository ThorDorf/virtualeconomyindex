using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.TradingCards;

public sealed class TradingCardSelectorTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);
    private static readonly HashSet<string> Nothing = [];

    [Fact]
    public void TheMostValuableCardsOfEverySetAreFollowedNewestSetFirst()
    {
        var items = Select([.. CreateSet(1, "Old", 1999, 5, 4, 3, 2), .. CreateSet(2, "New", 2025, 10, 30, 20)], Nothing, Today, CreateOptions());

        Assert.Equal(["Card 21 21/99 New", "Card 22 22/99 New", "Card 10 10/99 Old", "Card 11 11/99 Old"], items.Select(item => item.Name));
        Assert.Equal(["New", "New", "Old", "Old"], items.Select(item => item.CategoryName));
    }

    [Fact]
    public void FurtherCardsOfASetAreFollowedWhenTheyAreValuableAndComeAfterTheFirstOnesOfEverySet()
    {
        var options = CreateOptions();
        options.MaximumValuableCardsPerSet = 3;
        options.ValuableCardPriceUnitedStatesDollars = 10m;

        var items = Select([.. CreateSet(1, "Old", 1999, 50, 40, 9), .. CreateSet(2, "New", 2025, 40, 30, 20, 15)], Nothing, Today, options);

        Assert.Equal(["20", "21", "10", "11", "22"], items.Select(item => item.SourceKey));
    }

    [Fact]
    public void ASealedProductTakesTheFirstKindThatFitsAndKeepsItsName()
    {
        var box = CreateSealed(1, "Evolving Skies Booster Box", 900);
        var items = SelectSealed(
            [box, CreateSealed(2, "Evolving Skies Booster Box Case", 5000), CreateSealed(3, "Base Set booster box", 15000), CreateSealed(4, "Playmat", 40), CreateSealed(5, "Jungle Booster Box", 4)],
            Nothing);

        Assert.Equal(["Base Set booster box", "Evolving Skies Booster Box", "Evolving Skies Booster Box Case"], items.Select(item => item.Name));
        Assert.Equal(["Booster Boxes", "Booster Boxes", "Cases"], items.Select(item => item.CategoryName));
        Assert.Equal(new SealedTradingCardProduct("Booster Boxes", 1, 7, "Set", new DateOnly(2020, 1, 1)), SealedTradingCardProduct.TryRead(items[1].AttributesJson));
    }

    [Fact]
    public void ASealedProductWaitsForItsReleaseUnlessItsGroupIsNoSetAndStaysOnceFollowed()
    {
        var fresh = CreateSealed(1, "Fresh Booster Box", 200) with { SetReleasedOn = Today };

        Assert.Empty(SelectSealed([fresh], Nothing));
        Assert.Single(SelectSealed([fresh with { Prices = [new TcgCsvPrice(1, "Normal", 1m)] }], new HashSet<string> { "1" }));
        var withoutSet = Assert.Single(SelectSealed([fresh with { SetName = "Miscellaneous" }], Nothing));
        var facts = SealedTradingCardProduct.TryRead(withoutSet.AttributesJson)!;
        Assert.Null(facts.SetName);
        Assert.Null(facts.SetReleasedOn);
    }

    [Fact]
    public void ACardIsNoSealedProduct() =>
        Assert.Null(SealedTradingCardProduct.TryRead(Select(CreateSet(1, "Old", 1999, 50, 40), Nothing, Today, CreateOptions())[0].AttributesJson));

    [Fact]
    public void ASetWithTooFewValuableCardsOrJustReleasedWaits()
    {
        TcgCsvCard[] cards = [.. CreateSet(1, "Cheap", 1999, 5, 1, 1), .. CreateSet(2, "Fresh", 2026, 50, 40).Select(card => card with { SetReleasedOn = Today.AddDays(-6) })];

        Assert.Empty(Select(cards, Nothing, Today, CreateOptions()));
        Assert.Equal(2, Select(cards, Nothing, Today.AddDays(1), CreateOptions()).Count);
    }

    [Fact]
    public void AFollowedCardStaysWhenOthersPassItAndTheNewMostValuableOneIsAdded()
    {
        var items = Select(CreateSet(1, "Old", 1999, 50, 40, 1), new HashSet<string> { "12", "10" }, Today, CreateOptions());

        Assert.Equal(["10", "11", "12"], items.Select(item => item.SourceKey));
    }

    [Fact]
    public void TheMainFinishIsTheFirstVariantAndDecidesTheRank()
    {
        var card = CreateSet(1, "Old", 1999, 10)[0] with
        {
            Prices = [new TcgCsvPrice(10, "1st Edition Holofoil", 900m), new TcgCsvPrice(10, "Some New Finish", 5m), new TcgCsvPrice(10, "Unlimited Holofoil", 40m)],
        };

        var item = Select([card, CreateSet(1, "Old", 1999, 0, 50)[1]], Nothing, Today, CreateOptions())[1];

        Assert.Equal(["Unlimited Holofoil", "1st Edition Holofoil", "Some New Finish"], item.Variants.Select(variant => variant.Label));
        Assert.Equal("10:Unlimited Holofoil", item.Variants[0].ExternalItemIdentifier);
    }

    [Fact]
    public void AYuGiOhCardIsNamedByItsCodeWithTheRarityOrSetOnlyWhereTheCodeIsNotEnough()
    {
        var card = CreateSet(1, "The Legend of Blue Eyes White Dragon", 2002, 50)[0] with { Name = "Dark Magician", Number = "LOB-005" };
        var names = YuGiOhCardsCatalogueImportJob.CreateCardNames(
        [
            card,
            card with { ProductIdentifier = 2, Number = "PP02-EN001", Rarity = "Super Rare" },
            card with { ProductIdentifier = 3, Number = "PP02-EN001", Rarity = "Secret Rare" },
            card with { ProductIdentifier = 4, Number = "LOB-EN005", SetIdentifier = 4, SetName = "Worldwide English" },
            card with { ProductIdentifier = 5, Number = "LOB-EN005", SetIdentifier = 5, SetName = "25th Anniversary Edition" },
        ]);

        Assert.Equal(
            [
                "Dark Magician LOB-005",
                "Dark Magician (Super Rare) PP02-EN001",
                "Dark Magician (Secret Rare) PP02-EN001",
                "Dark Magician LOB-EN005 Worldwide English",
                "Dark Magician LOB-EN005 25th Anniversary Edition",
            ],
            names.OrderBy(name => name.Key == card.ProductIdentifier ? 0 : name.Key).Select(name => name.Value));
    }

    [Fact]
    public void ACardWithoutAPriceIsNotFollowedButCountsForTheNamesOfTheOthers()
    {
        var card = CreateSet(1, "Old", 1999, 50)[0];
        var item = Assert.Single(TradingCardSelector.Select(
            [card, card with { ProductIdentifier = 99, SetIdentifier = 2, SetName = "Reprint", Prices = [] }],
            new HashSet<string> { "10", "99" },
            Today,
            CreateOptions(),
            YuGiOhCardsCatalogueImportJob.CreateCardNames,
            YuGiOhCardsCatalogueImportJob.CreateCardAttributes));

        Assert.Equal("Card 10 10/99 Old", item.Name);
    }

    [Fact]
    public void TheFactsOfACardAreStoredInFull()
    {
        var item = Assert.Single(TradingCardSelector.Select(
            [.. CreateSet(1, "Old", 1999, 50)],
            new HashSet<string> { "10" },
            Today,
            CreateOptions(),
            YuGiOhCardsCatalogueImportJob.CreateCardNames,
            YuGiOhCardsCatalogueImportJob.CreateCardAttributes));

        Assert.Equal(new YuGiOhCard("Card 10", 10, 1, "Old", "10/99", "Rare", null), GameAttributeSerializer.Deserialize<YuGiOhCard>(item.AttributesJson));
    }

    private static IReadOnlyList<ExchangeCatalogueItem> Select(IReadOnlyCollection<TcgCsvCard> cards, IReadOnlySet<string> followedSourceKeys, DateOnly today, TradingCardsCatalogueImportJobOptions options) =>
        TradingCardSelector.Select(cards, followedSourceKeys, today, options, PokemonCardsCatalogueImportJob.CreateCardNames, PokemonCardsCatalogueImportJob.CreateCardAttributes);

    private static IReadOnlyList<ExchangeCatalogueItem> SelectSealed(IReadOnlyCollection<TcgCsvCard> products, IReadOnlySet<string> followedSourceKeys)
    {
        var options = CreateOptions();
        options.SealedProductMinimumPriceUnitedStatesDollars = 5m;
        options.GroupsThatAreNoSet = ["Miscellaneous"];
        options.SealedProductKinds =
        [
            new SealedProductKindOptions { Name = "Cases", IsShownLast = true, NamePattern = @"\bCase\b" },
            new SealedProductKindOptions { Name = "Booster Boxes", NamePattern = @"\bBooster Box\b" },
        ];
        return TradingCardSelector.SelectSealedProducts(products, followedSourceKeys, Today, options);
    }

    private static TcgCsvCard CreateSealed(int identifier, string name, int price) =>
        new(identifier, 7, "Set", new DateOnly(2020, 1, 1), name, string.Empty, null, null, [new TcgCsvPrice(identifier, "Normal", price)], IsSealed: true);

    private static TradingCardsCatalogueImportJobOptions CreateOptions() => new()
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
