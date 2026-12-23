namespace VirtualEconomyIndex.Web.Components.TradingCard;

/// <summary>What a drawn trading card shows. It is our own drawing, or, in a game that allows it, the whole unaltered picture of the real card.</summary>
/// <param name="Name">The name of the card, such as "Umbreon VMAX".</param>
/// <param name="Edition">The quieter line below the name, such as "Alternate Art Secret", or null.</param>
/// <param name="Number">The number printed on the card, or null.</param>
/// <param name="SetName">The set, or null.</param>
/// <param name="DailyCloses">The closes that draw the landscape on the card, oldest first. Fewer than two leave it plain.</param>
/// <param name="Look">The colour, the frame and the foil.</param>
/// <param name="Url">The page of the card; null when the card stands inside a link or on its own page.</param>
public sealed record TradingCardContent(
    string Name,
    string? Edition,
    string? Number,
    string? SetName,
    IReadOnlyList<decimal> DailyCloses,
    TradingCardLook Look,
    string? Url = null)
{
    /// <summary>The picture of the real card in place of the drawing. It is shown whole and as it is: nothing lies over it, and it neither turns nor shines.</summary>
    public TradingCardPicture? Picture { get; init; }

    /// <summary>The price in words below a card of the row on a stage, or null.</summary>
    public string? PriceText { get; init; }
}

/// <summary>The picture of a real card.</summary>
/// <param name="Url">The address for a browser without <c>srcset</c>.</param>
/// <param name="SourceSet">All sizes for the <c>srcset</c> attribute.</param>
public sealed record TradingCardPicture(string Url, string SourceSet);

/// <summary>How a card looks.</summary>
/// <param name="Hue">The hue step 0 to 11 of <c>tokens/item-tint.css</c>, or null for grey.</param>
/// <param name="Tone">How light and how colourful the face is.</param>
/// <param name="Frame">The metal of the frame.</param>
/// <param name="Foil">How strongly the face shines.</param>
public sealed record TradingCardLook(int? Hue, TradingCardTone Tone, TradingCardFrame Frame, TradingCardFoil Foil);

/// <summary>How light and how colourful the face of a card is.</summary>
public enum TradingCardTone
{
    Rich,
    Dark,
    Light,
}

/// <summary>The metal of the frame of a card.</summary>
public enum TradingCardFrame
{
    Tinted,
    Silver,
    Gold,
    Black,
}

/// <summary>How strongly the face of a card shines, from paper to full foil.</summary>
public enum TradingCardFoil
{
    None,
    Soft,
    Strong,
    Full,
}
