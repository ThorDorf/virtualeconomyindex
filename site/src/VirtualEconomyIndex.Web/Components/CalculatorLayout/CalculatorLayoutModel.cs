namespace VirtualEconomyIndex.Web.Components.CalculatorLayout;

/// <summary>
/// The data of a tool page (design document section 4.8). A page puts an instance under <see cref="ViewDataKey"/>
/// in its view data before it uses <c>_CalculatorLayout</c>.
/// </summary>
/// <param name="Title">The heading of the page.</param>
/// <param name="Purpose">One sentence that says what the calculator does.</param>
/// <param name="ResultsHeading">The heading of the result area.</param>
public sealed record CalculatorLayoutModel(string Title, string Purpose, string ResultsHeading = "Result")
{
    /// <summary>The view data key the layout reads the model from.</summary>
    public const string ViewDataKey = "CalculatorLayout";
}
