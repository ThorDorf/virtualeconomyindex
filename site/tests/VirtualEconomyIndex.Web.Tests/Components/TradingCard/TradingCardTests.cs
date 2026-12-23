using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.TradingCard;

public sealed class TradingCardTests
{
    private const string Card = """{"cardName":"Umbreon VMAX (Alternate Art Secret) (Staff)","number":"215/203","setName":"Evolving Skies","rarity":"Prismatic Secret Rare","cardType":"Basic Water"}""";

    [Fact]
    public void TheLookComesFromTheKindAndTheLongestKnownPartOfTheRarity()
    {
        var card = TradingCardFactoryFixture.Create().Create("cards", Card, [1m, 2m], "/cards/items/umbreon/")!;

        Assert.Equal(("Umbreon VMAX", "Alternate Art Secret, Staff"), (card.Name, card.Edition));
        Assert.Equal(new TradingCardLook(8, TradingCardTone.Light, TradingCardFrame.Silver, TradingCardFoil.Full), card.Look);
    }

    [Theory]
    [InlineData("Normal MOnster", 3)]
    [InlineData("Normal Spell", 5)]
    [InlineData("Water/Effect Monster", 8)]
    [InlineData("Effect Monster", null)]
    public void TheWholeKindWinsBeforeItsFirstKnownWord(string cardType, int? hue) =>
        Assert.Equal(hue, TradingCardFactoryFixture.Create().Create("cards", $$"""{"cardName":"Umbreon","cardType":"{{cardType}}"}""", [])!.Look.Hue);

    [Fact]
    public void AnUnknownKindAndRarityGetTheOtherLook()
    {
        var look = TradingCardFactoryFixture.Create().Create("cards", """{"cardName":"Umbreon"}""", [])!.Look;

        Assert.Equal((null, TradingCardTone.Dark), (look.Hue, look.Tone));
    }

    [Theory]
    [InlineData("other-game", Card)]
    [InlineData("cards", null)]
    [InlineData("cards", "{broken")]
    [InlineData("cards", """{"sealedKind":"Booster Boxes","productIdentifier":1,"setIdentifier":2}""")]
    public void OnlyACardOfAGameWithCardsIsDrawn(string gameSlug, string? attributesJson) =>
        Assert.Null(TradingCardFactoryFixture.Create().Create(gameSlug, attributesJson, []));

    [Fact]
    public void ThePriceLineFillsTheWidthAndIsReadTheSameUnderEveryCulture()
    {
        var ridges = TradingCardViewComponent.BuildRidges([10m, 20m, 15m, 15m]);

        Assert.Equal(5, ridges.Count);
        Assert.StartsWith("-10,430 -10,268 0,268 100,140 200,204 300,204", ridges[0], StringComparison.Ordinal);
        Assert.Empty(TradingCardViewComponent.BuildRidges([10m]));
        Assert.StartsWith("-10,430 -10,204 0,204", TradingCardViewComponent.BuildRidges([10m, 10m])[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(new[] { 5, 5, 9, 5, 5 }, true)]
    [InlineData(new[] { 5, 6, 7, 8 }, false)]
    [InlineData(new int[0], true)]
    public void ACardWithOneStepOrSpikeIsQuiet(int[] closes, bool isQuiet) =>
        Assert.Equal(isQuiet, TradingCardViewComponent.IsQuiet([.. closes.Select(close => (decimal)close)]));

    [Fact]
    public async Task TheCardIsALinkOnlyWithAPageAndNeedsNoStyleAttribute()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "trading-card");

        foreach (var (caseName, _, content) in TradingCardFixtures.Cases)
        {
            var card = document.Case("trading-card--" + caseName).QuerySelector(".trading-card")!;
            Assert.Equal(content.Url is null ? "span" : "a", card.LocalName);
            Assert.Contains(content.Name, card.TextContent, StringComparison.Ordinal);
            Assert.Empty(card.QuerySelectorAll("[style]"));
            Assert.Equal(content.DailyCloses.Count > 0, card.QuerySelector("svg") is not null);
        }
    }

    [Theory]
    [InlineData("Charizard", false)]
    [InlineData("Blue-Eyes White Dragon, the White Phantom Beast", true)]
    public void ALongNameIsSetSmallerSoThatItEndsAboveThePriceLine(string name, bool isLong) =>
        Assert.Equal(isLong, TradingCardViewComponent.IsLong(name));

    [Theory]
    [InlineData(9, 9)]
    [InlineData(10, 5)]
    [InlineData(12, 6)]
    [InlineData(13, 9)]
    [InlineData(19, 9)]
    public void ASecondPageWithOneRowSharesTheCardsOfTheFirst(int count, int pageSize) =>
        Assert.Equal(pageSize, TradingCardBinderViewComponent.PageSizeOf(count));

    [Fact]
    public async Task ABinderHasNinePocketsToAPageAndARowOnlyOne()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "trading-card-binder");

        var pages = document.Case("trading-card-binder--pages").QuerySelectorAll(".trading-card-page");
        Assert.Equal([9, 5], pages.Select(page => page.QuerySelectorAll(".trading-card-pocket").Length));
        Assert.Equal("1st Edition", Assert.Single(pages[0].QuerySelectorAll(".trading-card-pocket__label")).TextContent);
        var row = Assert.Single(document.Case("trading-card-binder--row").QuerySelectorAll(".trading-card-page"));
        Assert.Null(Assert.Single(row.QuerySelectorAll(".trading-card-pocket--current")).QuerySelector("a"));
    }

    [Fact]
    public async Task AFanHoldsTheCardsInTheirOrder()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "trading-card-fan");

        Assert.Equal(5, document.Case("trading-card-fan--five").QuerySelectorAll(".trading-card").Length);
        Assert.Equal(TradingCardFixtures.Hand[0].Name, document.Case("trading-card-fan--three").QuerySelector(".trading-card__name")!.FirstChild!.TextContent.Trim());
    }
}
