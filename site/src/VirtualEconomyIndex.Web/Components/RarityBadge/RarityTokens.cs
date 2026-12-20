namespace VirtualEconomyIndex.Web.Components.RarityBadge;

/// <summary>
/// Maps a rarity grade or an item quality to its colour token name (design document section 2.2). Other components reuse it.
/// The token names are defined in <c>Styles/tokens/rarity-cs2.css</c>.
/// </summary>
public static class RarityTokens
{
    /// <summary>Returns the colour token name of a rarity grade, for example <c>--color-rarity-covert</c>.</summary>
    /// <param name="grade">The grade.</param>
    public static string GetColourToken(RarityGrade grade) => grade switch
    {
        RarityGrade.Consumer => "--color-rarity-consumer",
        RarityGrade.Industrial => "--color-rarity-industrial",
        RarityGrade.MilSpec => "--color-rarity-mil-spec",
        RarityGrade.Restricted => "--color-rarity-restricted",
        RarityGrade.Classified => "--color-rarity-classified",
        RarityGrade.Covert => "--color-rarity-covert",
        RarityGrade.Extraordinary => "--color-rarity-extraordinary",
        _ => throw new ArgumentOutOfRangeException(nameof(grade), grade, "Unknown rarity grade."),
    };

    /// <summary>
    /// Returns the colour token name of a quality, for example <c>--color-quality-stattrak</c>. <see cref="ItemQuality.None"/>
    /// has no colour and is rejected: callers check for it first.
    /// </summary>
    /// <param name="quality">The quality, other than <see cref="ItemQuality.None"/>.</param>
    public static string GetColourToken(ItemQuality quality) => quality switch
    {
        ItemQuality.StatTrak => "--color-quality-stattrak",
        ItemQuality.Souvenir => "--color-quality-souvenir",
        _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, "A quality with a colour is required."),
    };
}
