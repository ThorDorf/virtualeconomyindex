namespace VirtualEconomyIndex.Web.Tests.Components.TradingCard;

public sealed class TradingCardPictureTests
{
    private const string Picture = "https://cards.example.test/normal/front/7/1/71357a3d.jpg";

    [Fact]
    public void AGameWithPicturesShowsTheRealOneInItsSizes()
    {
        var card = TradingCardFactoryFixture.Create().Create("pictures", """{"colours":["G"]}""", [], itemName: "Gaea's Cradle", imageSourceUrl: Picture)!;

        Assert.Equal("https://cards.example.test/grid/front/7/1/71357a3d.webp", card.Picture!.Url);
        Assert.Equal(
            "https://cards.example.test/thumb/front/7/1/71357a3d.webp 146w, https://cards.example.test/grid/front/7/1/71357a3d.webp 488w",
            card.Picture.SourceSet);
        Assert.Equal((5, "Gaea's Cradle"), (card.Look.Hue, card.PictureName));
    }

    [Theory]
    [InlineData("""{"colours":["G","R"]}""", 2)]
    [InlineData("""{"colours":[]}""", 9)]
    public void SeveralColoursAndNoneHaveAColourOfTheirOwn(string attributes, int hue) =>
        Assert.Equal(hue, TradingCardFactoryFixture.Create().Create("pictures", attributes, [], itemName: "Card", imageSourceUrl: Picture)!.Look.Hue);

    [Fact]
    public void WithoutAPictureSuchAGameShowsNoCard() =>
        Assert.Null(TradingCardFactoryFixture.Create().Create("pictures", "{}", [], itemName: "Card"));
}
