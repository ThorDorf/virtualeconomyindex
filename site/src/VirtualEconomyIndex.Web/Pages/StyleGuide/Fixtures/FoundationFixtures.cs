using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Components.StyleGuide;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static data of the foundation pages: the tokens page (<c>/style-guide/tokens/</c>) and the layout page (<c>/style-guide/layout/</c>).</summary>
public static class FoundationFixtures
{
    /// <summary>The allowed spacing steps, as multiples of <c>--spacing</c> (design document section 2.4).</summary>
    public static IReadOnlyList<int> SpacingSteps { get; } = [1, 2, 3, 4, 6, 8, 12, 16];

    /// <summary>Pixels in one rem, used to print the pixel size of a spacing step.</summary>
    public const int PixelsPerRem = 16;

    /// <summary>The five advertising slots in page order (design document section 3.5).</summary>
    public static IReadOnlyList<AdvertisingSlotName> Slots { get; } =
    [
        AdvertisingSlotName.Leaderboard,
        AdvertisingSlotName.Rail,
        AdvertisingSlotName.InContent,
        AdvertisingSlotName.AfterContent,
        AdvertisingSlotName.Anchor,
    ];

    /// <summary>The modes in which each slot is shown as its own case: the house promotion and the empty network box. The mode "none" renders nothing and has one case of its own.</summary>
    public static IReadOnlyList<AdvertisingPreviewMode> VisibleModes { get; } =
    [
        AdvertisingPreviewMode.House,
        AdvertisingPreviewMode.Network,
    ];

    /// <summary>The trail of the layout page's breadcrumb.</summary>
    public static IReadOnlyList<Components.Breadcrumb.BreadcrumbItem> LayoutTrail { get; } =
    [
        new("Home", "/"),
        new("Style guide", "/style-guide/"),
        new("Layout", "/style-guide/layout/"),
    ];

    /// <summary>The slot name in lowercase with hyphens, as used in case names and the <c>data-advertising-slot</c> attribute.</summary>
    public static string KebabName(AdvertisingSlotName slot) => AdvertisingSlotViewComponent.ToKebabName(slot);
}
