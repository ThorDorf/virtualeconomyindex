using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Components.TradingCard;

/// <summary>The <c>TradingCards</c> configuration section: how the cards of each game look. A game that is not named draws no cards.</summary>
public sealed class TradingCardOptions : IValidatableObject
{
    public const string SectionName = "TradingCards";

    /// <summary>The looks by game slug.</summary>
    public Dictionary<string, TradingCardGameOptions> Games { get; } = new(StringComparer.Ordinal);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var (slug, game) in Games)
        {
            if (game.Colours.Values.Append(game.OtherColour).Any(colour => colour.Hue is < 0 or >= ItemTintColour.HueCount))
            {
                yield return new ValidationResult($"A hue of {SectionName}:Games:{slug} is not 0 to {ItemTintColour.HueCount - 1}.");
            }
        }
    }
}

/// <summary>The looks of the cards of one game.</summary>
public sealed class TradingCardGameOptions
{
    /// <summary>The name in <see cref="Colours"/> of a card with more than one colour.</summary>
    public const string SeveralColours = "Several";

    /// <summary>
    /// The real width of the picture of a card, by the item picture size (<c>Images:Sizes</c>) that gives it. A game that names any shows the
    /// real, unaltered pictures of its cards; only a game whose publisher and source allow that may.
    /// </summary>
    public Dictionary<int, int> PictureWidths { get; } = [];

    /// <summary>The colour by a word of the card type, such as <c>Fire</c>. Of a type with several words the first one named here counts.</summary>
    public Dictionary<string, TradingCardColourOptions> Colours { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The colour of a card whose type names none of <see cref="Colours"/>.</summary>
    public TradingCardColourOptions OtherColour { get; set; } = new();

    /// <summary>The foil by a part of the rarity as the source names it; the longest part that fits counts.</summary>
    public Dictionary<string, TradingCardFoil> Foils { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The foil of a rarity not named in <see cref="Foils"/>.</summary>
    public TradingCardFoil OtherFoil { get; set; } = TradingCardFoil.Soft;

    /// <summary>The frame by a part of the rarity, chosen in the same way.</summary>
    public Dictionary<string, TradingCardFrame> Frames { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The frame of a rarity not named in <see cref="Frames"/>.</summary>
    public TradingCardFrame OtherFrame { get; set; } = TradingCardFrame.Tinted;
}

/// <summary>The colour of a kind of card.</summary>
public sealed class TradingCardColourOptions
{
    /// <summary>The hue step 0 to 11, 30 degrees each; null for grey.</summary>
    public int? Hue { get; set; }

    public TradingCardTone Tone { get; set; } = TradingCardTone.Rich;
}
