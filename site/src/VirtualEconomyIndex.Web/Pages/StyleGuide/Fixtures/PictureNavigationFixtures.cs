using VirtualEconomyIndex.Web.Components.PictureNavigation;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the PictureNavigation examples.</summary>
public static class PictureNavigationFixtures
{
    public const string Label = "Categories";

    public static IReadOnlyList<PictureNavigationItem> Nine { get; } =
        new[] { "Picks", "Knives", "Gloves", "Rifles", "Snipers", "Pistols", "Cases", "Stickers", "Agents" }
            .Select((name, index) => new PictureNavigationItem(name, "#", ItemImageFixtures.ImageKey, index == 0))
            .ToList();

    public static IReadOnlyList<PictureNavigationItem> MissingPicture { get; } =
    [
        new("Knives", "#", ItemImageFixtures.ImageKey), new("Charms", "#", null), new("Cases", "#", ItemImageFixtures.ImageKey),
    ];
}
