using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Tests.Components.TradingCard;

/// <summary>A card factory for one invented game, <c>cards</c>.</summary>
internal static class TradingCardFactoryFixture
{
    public static TradingCardFactory Create()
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
        options.Games["cards"] = game;
        
        // A game whose own pictures may be shown, whole and unaltered.
        var pictures = new TradingCardGameOptions { OtherColour = new TradingCardColourOptions { Hue = 9 } };
        pictures.PictureWidths[256] = 146;
        pictures.PictureWidths[512] = 488;
        pictures.Colours["G"] = new TradingCardColourOptions { Hue = 5 };
        pictures.Colours[TradingCardGameOptions.SeveralColours] = new TradingCardColourOptions { Hue = 2 };
        options.Games["pictures"] = pictures;
        var images = new ItemImageOptions { SteamBaseUrl = "https://images.example.test/", ScryfallBaseUrl = "https://cards.example.test/" };
        images.ScryfallSizeNames[256] = "small";
        images.ScryfallSizeNames[512] = "normal";
        return new TradingCardFactory(Options.Create(options), new ItemImageUrlProvider(Options.Create(images)));
    }
}
