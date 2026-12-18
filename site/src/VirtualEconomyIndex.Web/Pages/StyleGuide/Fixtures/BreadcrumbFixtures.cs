using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample trails for the breadcrumb style guide examples.</summary>
public static class BreadcrumbFixtures
{
    /// <summary>The longest realistic last entry: exactly 60 characters.</summary>
    public const string LongName = "AK-47 | Redline (Field-Tested) StatTrak Sample Name Longer a";

    public static IReadOnlyList<BreadcrumbItem> TwoLevels { get; } =
    [
        new("Counter-Strike 2", "/cs2/"),
        new("AK-47 | Redline", "/cs2/items/ak-47-redline/"),
    ];

    public static IReadOnlyList<BreadcrumbItem> FiveLevels { get; } =
    [
        new("Home", "/"),
        new("Counter-Strike 2", "/cs2/"),
        new("Rifles", "/cs2/rifles/"),
        new("AK-47", "/cs2/rifles/ak-47/"),
        new("AK-47 | Redline (Field-Tested)", "/cs2/items/ak-47-redline/field-tested/"),
    ];

    public static IReadOnlyList<BreadcrumbItem> LongNames { get; } =
    [
        new("Counter-Strike 2", "/cs2/"),
        new("Rifles", "/cs2/rifles/"),
        new(LongName, "/cs2/items/long-name/"),
    ];

    public static IReadOnlyList<BreadcrumbItem> MobileOverflow { get; } =
    [
        new("Home", "/"),
        new("Counter-Strike 2", "/cs2/"),
        new("Rifles", "/cs2/rifles/"),
        new("AK-47", "/cs2/rifles/ak-47/"),
        new(LongName, "/cs2/items/long-name/"),
    ];

    public static IReadOnlyList<BreadcrumbItem> Empty { get; } = [];
}
