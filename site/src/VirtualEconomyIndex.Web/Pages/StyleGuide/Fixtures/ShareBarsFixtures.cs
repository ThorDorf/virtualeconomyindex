using VirtualEconomyIndex.Web.Components.ShareBars;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the ShareBars examples.</summary>
public static class ShareBarsFixtures
{
    public static IReadOnlyList<ShareBar> Links { get; } =
    [
        new("Waxpeer", 46.2m, "46.2%", "#", "Compare with Skinport"),
        new("Skinport", 31.5m, "31.5%", "#", "Compare with Waxpeer"),
        new("Steam Community Market", 0m, "0.0%", "#"),
    ];

    public static IReadOnlyList<ShareBar> WithoutLinks { get; } = Links.Select(bar => new ShareBar(bar.Name, bar.Percent, bar.ValueText)).ToList();
}
