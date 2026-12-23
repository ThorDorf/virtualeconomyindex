using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Tests.Components.TradingCard;

/// <summary>The looks of Yu-Gi-Oh! cards as configured, for card types and rarities as the source writes them.</summary>
public sealed class YuGiOhCardLooksTests
{
    private static readonly TradingCardFactory Factory = CreateFactory();

    [Theory]
    [InlineData("Normal Monster", 3, TradingCardTone.Light)]
    [InlineData("Effect MOnster", 2, TradingCardTone.Rich)]
    [InlineData("Normal Spell", 6, TradingCardTone.Rich)]
    [InlineData("Ritual Spell", 6, TradingCardTone.Rich)]
    [InlineData("Continuous Trap", 11, TradingCardTone.Rich)]
    [InlineData("Effect Fusion Monster", 10, TradingCardTone.Rich)]
    [InlineData("Synchro/Tuner/Effect Monster", null, TradingCardTone.Light)]
    [InlineData("XYZ", null, TradingCardTone.Dark)]
    [InlineData("", null, TradingCardTone.Rich)]
    public void TheColourFollowsTheKindOfCard(string cardType, int? hue, TradingCardTone tone)
    {
        var look = LookOf(cardType, "Common");

        Assert.Equal((hue, tone), (look.Hue, look.Tone));
    }

    [Theory]
    [InlineData("Common", TradingCardFoil.None, TradingCardFrame.Tinted)]
    [InlineData("Super Rare", TradingCardFoil.Soft, TradingCardFrame.Tinted)]
    [InlineData("Ultra Rare", TradingCardFoil.Strong, TradingCardFrame.Tinted)]
    [InlineData("Secret Rare", TradingCardFoil.Strong, TradingCardFrame.Silver)]
    [InlineData("Quarter Century Secret Rare", TradingCardFoil.Full, TradingCardFrame.Gold)]
    [InlineData("Starlight Rare", TradingCardFoil.Full, TradingCardFrame.Silver)]
    [InlineData("Ghost/Gold Rare", TradingCardFoil.Full, TradingCardFrame.Gold)]
    [InlineData("Duel Terminal Ultra Parallel Rare", TradingCardFoil.Soft, TradingCardFrame.Tinted)]
    public void TheShineFollowsTheRarity(string rarity, TradingCardFoil foil, TradingCardFrame frame)
    {
        var look = LookOf("Effect Monster", rarity);

        Assert.Equal((foil, frame), (look.Foil, look.Frame));
    }

    private static TradingCardLook LookOf(string cardType, string rarity) =>
        Factory.Create("yu-gi-oh", $$"""{"cardName":"Dark Magician","rarity":"{{rarity}}","cardType":"{{cardType}}"}""", [])!.Look;

    private static TradingCardFactory CreateFactory()
    {
        var options = new TradingCardOptions();
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.TradingCards.YuGiOh.json"))
            .Build()
            .GetSection(TradingCardOptions.SectionName)
            .Bind(options);
        return new TradingCardFactory(Options.Create(options), new ItemImageUrlProvider(Options.Create(new ItemImageOptions { SteamBaseUrl = "https://images.example.test/" })));
    }
}
