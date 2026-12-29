using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>What <c>_ToolLayout.cshtml</c> prints around a tool. A page puts it under <see cref="ViewDataKey"/> in its view data.</summary>
/// <param name="Heading">The heading of the page.</param>
/// <param name="Trail">The breadcrumb.</param>
/// <param name="Tint">The colour of the ground: hue step 0 to 11, or null for the neutral ground.</param>
/// <param name="Answer">The answer, read out to screen readers when it changes ; null without one.</param>
/// <param name="OtherTools">The other tools of the game, shown at the end.</param>
/// <param name="Shops">The marketplaces that sell the item at these prices; null where that makes no sense.</param>
public sealed record ToolFrame(
    string Heading,
    IReadOnlyList<BreadcrumbItem> Trail,
    int? Tint,
    ToolAnswer? Answer,
    IReadOnlyList<ToolCard> OtherTools,
    ToolShops? Shops)
{
    public const string ViewDataKey = "ToolFrame";
}
