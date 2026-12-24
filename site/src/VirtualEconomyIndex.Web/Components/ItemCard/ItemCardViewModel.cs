namespace VirtualEconomyIndex.Web.Components.ItemCard;

/// <summary>What the item card prints; <see cref="WatchPath"/> is what its star watches when that is not the page it links to; <see cref="EdgeClass"/> is the class of its rarity colour, or null without a grade.</summary>
public sealed record ItemCardViewModel(
    string Name,
    string? Url,
    string? ImageKey,
    decimal? Price,
    decimal? ChangePercent,
    string ChangeWindow,
    string? EdgeClass,
    string Tint,
    string? Note = null,
    string? WatchPath = null,
    string? CurrencyCode = null)
{
    private const string Bar = " | ";

    /// <summary>The part of the name before its first bar ("AK-47"), without the star of knives and gloves, or null when it has none.</summary>
    public string? Kind => BarPosition is > 0 and var bar ? Name[..bar].TrimStart('★', ' ') : null;

    /// <summary>The rest of the name ("Redline").</summary>
    public string Finish => BarPosition is > 0 and var bar ? Name[(bar + Bar.Length)..] : Name.TrimStart('★', ' ');

    private int BarPosition => Name.IndexOf(Bar, StringComparison.Ordinal);
}
