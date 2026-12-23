using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the TradingCard, TradingCardFan and TradingCardBinder examples.</summary>
public static class TradingCardFixtures
{
    private static readonly IReadOnlyList<decimal> Closes = [.. SparklineFixtures.Gain];

    /// <summary>A card with every fact, the strongest foil and a link.</summary>
    public static TradingCardContent Full { get; } = new(
        "Night Fox VMAX", "Alternate Art Secret", "215/203", "Evolving Skies", Closes, new TradingCardLook(null, TradingCardTone.Dark, TradingCardFrame.Silver, TradingCardFoil.Full), "#");

    /// <summary>Every tone, frame and foil once, and a card without a price line, a set and a number.</summary>
    public static IReadOnlyList<(string CaseName, string Heading, TradingCardContent Card)> Cases { get; } =
    [
        ("full", "Dark, silver frame, full foil, a link", Full),
        ("strong-foil", "Rich, tinted frame, strong foil", new("Ember Drake ex", "Special Illustration", "199/165", "Ember Isles", Closes, new TradingCardLook(1, TradingCardTone.Rich, TradingCardFrame.Tinted, TradingCardFoil.Strong))),
        ("gold-frame", "Gold frame, soft foil", new("Tide Turtle", null, "2/102", "Base Set", Closes, new TradingCardLook(8, TradingCardTone.Rich, TradingCardFrame.Gold, TradingCardFoil.Soft))),
        ("light", "Light, black frame, no foil", new("Spark Mouse", "Staff, Prerelease", "58/102", "Base Set", Closes, new TradingCardLook(3, TradingCardTone.Light, TradingCardFrame.Black, TradingCardFoil.None))),
        ("bare", "A long name, no price line, no set, no number", new("Shimmering Serpent of the Everlasting Northern Lights", null, null, null, [], new TradingCardLook(5, TradingCardTone.Rich, TradingCardFrame.Tinted, TradingCardFoil.None))),
    ];

    /// <summary>A hand of five.</summary>
    public static IReadOnlyList<TradingCardContent> Hand { get; } = [.. Cases.Select(entry => entry.Card)];

    /// <summary>A page and a half: a gain, a loss, no price and a card with a label above its price.</summary>
    public static IReadOnlyList<TradingCardPocket> Pockets { get; } =
    [
        .. Enumerable.Range(0, 14).Select(index => new TradingCardPocket(
            Hand[index % Hand.Count] with { Url = "#" },
            index == 4 ? null : 1200m / (index + 1),
            index == 4 ? null : (index % 3 * 2.5m) - 2.5m,
            Label: index == 1 ? "1st Edition" : null)),
    ];

    /// <summary>The neighbours of a card in price, the card itself in the middle.</summary>
    public static IReadOnlyList<TradingCardPocket> Row { get; } =
        [.. Pockets.Take(5).Select((pocket, index) => index == 2 ? pocket with { IsCurrent = true, Card = pocket.Card with { Url = null } } : pocket)];
}
