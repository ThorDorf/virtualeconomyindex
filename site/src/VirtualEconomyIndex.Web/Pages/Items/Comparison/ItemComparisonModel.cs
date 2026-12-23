using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.PictureNavigation;

namespace VirtualEconomyIndex.Web.Pages.Items.Comparison;

/// <summary>The model of <c>_ItemComparison.cshtml</c>.</summary>
/// <param name="Choices">What the item can be compared with, by picture; the shown one is current.</param>
/// <param name="Answer">The comparison in one sentence, or why there is none.</param>
/// <param name="Chart">Both lines, or null when there is nothing to draw.</param>
/// <param name="WhatIfUrl">"What if you had bought it" for this item, or null when the game does not have the tool.</param>
public sealed record ItemComparisonModel(
    IReadOnlyList<PictureNavigationItem> Choices,
    string Answer,
    ComparisonChart? Chart,
    string? WhatIfUrl);
