using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>What <c>_ToolLayout.cshtml</c> prints around a tool. A page puts it under <see cref="ViewDataKey"/> in its view data.</summary>
/// <param name="Heading">The heading of the page.</param>
/// <param name="Purpose">One short sentence below it.</param>
/// <param name="Trail">The breadcrumb.</param>
/// <param name="Tint">The colour of the ground: hue step 0 to 11, or null for the neutral ground.</param>
/// <param name="Status">The answer in one sentence, read out to screen readers when it changes.</param>
/// <param name="OtherTools">The other tools of the game, shown at the end.</param>
public sealed record ToolFrame(
    string Heading,
    string Purpose,
    IReadOnlyList<BreadcrumbItem> Trail,
    int? Tint,
    string? Status,
    IReadOnlyList<ToolCard> OtherTools)
{
    public const string ViewDataKey = "ToolFrame";
}
