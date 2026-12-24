using VirtualEconomyIndex.Worker.Distribution.PriceNews;

namespace VirtualEconomyIndex.Web.Components.ShareCard;

/// <summary>What a share card shows. It has no field for a person or an account.</summary>
/// <param name="Title">The item, case or index.</param>
/// <param name="ValueText">The price or index value, formatted.</param>
/// <param name="ChangeText">The signed change, formatted; null leaves the line out.</param>
/// <param name="ChangePercent">The change behind <paramref name="ChangeText"/>, for the arrow.</param>
/// <param name="ChangeWindow">For example "in 30 days".</param>
/// <param name="Closes">The daily closes, oldest first; fewer than two draw no line.</param>
/// <param name="DateText">The day of the value, or the game of a result.</param>
/// <param name="SourceNote">What the value is.</param>
/// <param name="HueStep">The background colour, 0 to 11 as in <c>item-tint.css</c>; null is neutral.</param>
/// <param name="Marks">The answers of a finished round in their order, true for a right one; they stand where the line is.</param>
/// <param name="Picture">The picture of the item; with one the card is drawn bright, with the item as its largest part.</param>
public sealed record ShareCardModel(
    string Title,
    string ValueText,
    string? ChangeText,
    decimal? ChangePercent,
    string ChangeWindow,
    IReadOnlyList<decimal> Closes,
    string DateText,
    string SourceNote,
    int? HueStep,
    IReadOnlyList<bool>? Marks = null,
    ItemPicture? Picture = null);
