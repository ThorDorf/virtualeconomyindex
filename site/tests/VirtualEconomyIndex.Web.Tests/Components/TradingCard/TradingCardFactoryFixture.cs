using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.TradingCard;

namespace VirtualEconomyIndex.Web.Tests.Components.TradingCard;

/// <summary>A card factory for one game, the invented <c>cards</c> unless another is named.</summary>
internal static class TradingCardFactoryFixture
{
    public static TradingCardFactory Create(string gameSlug = "cards")
    {
        var options = new TradingCardOptions();
        var game = new TradingCardGameOptions { OtherColour = new TradingCardColourOptions { Tone = TradingCardTone.Dark } };
        game.Colours["Fire"] = new TradingCardColourOptions { Hue = 1 };
        game.Colours["Water"] = new TradingCardColourOptions { Hue = 8, Tone = TradingCardTone.Light };
        game.Colours["Normal Monster"] = new TradingCardColourOptions { Hue = 3 };
        game.Colours["Spell"] = new TradingCardColourOptions { Hue = 5 };
        game.Foils["Secret"] = TradingCardFoil.Strong;
        game.Foils["Prismatic"] = TradingCardFoil.Full;
        game.Frames["Secret"] = TradingCardFrame.Silver;
        options.Games[gameSlug] = game;
        return new TradingCardFactory(Options.Create(options));
    }
}
