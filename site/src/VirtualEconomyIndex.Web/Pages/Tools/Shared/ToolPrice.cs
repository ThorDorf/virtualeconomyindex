namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>A price a visitor sets: a large number with a slider below it, printed by <c>_ToolPrice.cshtml</c>.</summary>
/// <param name="Name">The query string name of the price; the slider adds its own fields to it.</param>
/// <param name="Label">What the price is, such as "Case price".</param>
/// <param name="Text">The price as entered, without the currency sign.</param>
/// <param name="Position">Where the slider stands, a place of <see cref="ToolPriceScale"/>.</param>
/// <param name="Error">What is wrong with the entered text, or null.</param>
/// <param name="Lowest">The first place of the slider.</param>
/// <param name="Highest">The last place of the slider.</param>
public sealed record ToolPrice(string Name, string Label, string Text, int Position, string? Error = null, int Lowest = 0, int Highest = ToolPriceScale.Steps);
