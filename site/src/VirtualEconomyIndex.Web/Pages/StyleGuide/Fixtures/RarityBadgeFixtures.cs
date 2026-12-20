using VirtualEconomyIndex.Web.Components.RarityBadge;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the RarityBadge style guide entry (convention C5 of the DES task file).</summary>
public static class RarityBadgeFixtures
{
    /// <summary>The grade of the stattrak and souvenir cases.</summary>
    public const RarityGrade QualityGrade = RarityGrade.Covert;

    /// <summary>The grades in page order, one case each.</summary>
    public static IReadOnlyList<RarityGrade> Grades { get; } =
    [
        RarityGrade.Consumer,
        RarityGrade.Industrial,
        RarityGrade.MilSpec,
        RarityGrade.Restricted,
        RarityGrade.Classified,
        RarityGrade.Covert,
        RarityGrade.Extraordinary,
    ];
}
