using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Components.CalculatorLayout;

/// <summary>
/// The data of a tool page (design document section 4.8). A page puts an instance under <see cref="ViewDataKey"/>
/// in its view data before it uses <c>_CalculatorLayout</c>.
/// </summary>
/// <param name="Title">The heading of the page.</param>
/// <param name="Purpose">One sentence that says what the calculator does.</param>
/// <param name="ResultsHeading">The heading of the result area, for screen readers.</param>
/// <param name="Tint">The background colour, hue step 0 to 11, or null for the neutral ground.</param>
/// <param name="Breadcrumb">The trail above the heading, or null for none.</param>
/// <param name="UpdatedAtUtc">When the tool or its prices changed last, or null to leave it out.</param>
public sealed record CalculatorLayoutModel(
    string Title,
    string Purpose,
    string ResultsHeading = "Result",
    int? Tint = null,
    IReadOnlyList<BreadcrumbItem>? Breadcrumb = null,
    DateTime? UpdatedAtUtc = null)
{
    /// <summary>The view data key the layout reads the model from.</summary>
    public const string ViewDataKey = "CalculatorLayout";
}
