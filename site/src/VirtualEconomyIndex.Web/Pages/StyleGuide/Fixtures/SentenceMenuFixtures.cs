using VirtualEconomyIndex.Web.Components.SentenceMenu;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the SentenceMenu examples.</summary>
public static class SentenceMenuFixtures
{
    public static IReadOnlyList<SentenceMenuItem> Amounts { get; } = [new("$10", "#"), new("$100", "#", true), new("$1,000", "#")];

    public static IReadOnlyList<SentenceMenuItem> Items { get; } =
    [
        new("Glove Case", "#", true, ItemImageFixtures.ImageKey, "$11.80"),
        new("AK-47 | Redline", "#", false, ItemImageFixtures.ImageKey, "$31.20"),
        new("Sticker | Ninjas in Pyjamas (Holo) | Katowice 2014", "#", false, ItemImageFixtures.ImageKey, "$12,450.00"),
        new("Charm without a picture", "#", false, null, "$2.10"),
    ];
}
