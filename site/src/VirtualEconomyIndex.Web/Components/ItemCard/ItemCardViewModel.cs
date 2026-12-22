namespace VirtualEconomyIndex.Web.Components.ItemCard;

/// <summary>What the item card prints; <see cref="EdgeClass"/> is the class of its rarity colour, or null without a grade.</summary>
public sealed record ItemCardViewModel(
    string Name,
    string Url,
    string? ImageKey,
    decimal? Price,
    decimal? ChangePercent,
    string ChangeWindow,
    string? EdgeClass);
