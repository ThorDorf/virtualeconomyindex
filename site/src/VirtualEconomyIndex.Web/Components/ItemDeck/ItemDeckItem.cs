namespace VirtualEconomyIndex.Web.Components.ItemDeck;

/// <summary>One item of an <see cref="ItemDeckContent"/>.</summary>
/// <param name="Name">The name without the kind, such as "Dragon Lore".</param>
/// <param name="Detail">The line below it, such as "AWP, Field-Tested"; null for none.</param>
/// <param name="Url">The page of the item.</param>
/// <param name="ImageKey">Its real picture.</param>
/// <param name="TintHue">The hue step of the picture.</param>
/// <param name="PriceText">The price as printed.</param>
/// <param name="ChangePercent">The change, or null when it is unknown or rounds to zero.</param>
/// <param name="ChangeWindow">The time of the change, such as "this week".</param>
public sealed record ItemDeckItem(
    string Name,
    string? Detail,
    string Url,
    string ImageKey,
    int? TintHue,
    string PriceText,
    decimal? ChangePercent,
    string ChangeWindow);
