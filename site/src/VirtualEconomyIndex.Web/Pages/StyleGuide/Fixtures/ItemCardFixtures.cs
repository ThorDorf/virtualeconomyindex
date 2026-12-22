using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.RarityBadge;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the ItemCard examples; every case name with its card.</summary>
public static class ItemCardFixtures
{
    private const string Url = "/style-guide/item-card/";

    /// <summary>The card most cases vary.</summary>
    public static readonly ItemGridEntry Default = new("AK-47 | Redline", Url, ItemImageFixtures.ImageKey, 31.65m, null, null, RarityGrade.Classified);

    /// <summary>The cases by name.</summary>
    public static readonly IReadOnlyList<(string CaseName, string Title, ItemGridEntry Entry, string? ForcedState)> Cases =
    [
        ("default", "Default", Default, null),
        ("gain", "Gain", Default with { ChangePercent = 5.1m }, null),
        ("loss", "Loss", Default with { ChangePercent = -4.1m }, null),
        ("no-grade", "Without a grade", Default with { Grade = null }, null),
        ("missing-price", "Without a price or picture", Default with { Price = null, ImageKey = ItemImageFixtures.EmptyKey }, null),
        ("sixty-character-name", "A name of 60 characters", Default with { Name = "Sticker Slab | Natus Vincere (Holo) | Copenhagen 2024 Champs" }, null),
        ("hover", "Hover", Default, "hover"),
        ("focus", "Focus", Default, "focus"),
    ];
}
