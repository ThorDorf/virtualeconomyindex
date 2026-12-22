using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using VirtualEconomyIndex.Web.Components.CalculatorLayout;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>
/// Sample content of the calculator layout style guide entry: a calculator that multiplies the price of one item. Every
/// case reads its own query string name, so that the behaviour tests see a result that the server computed.
/// </summary>
public static class CalculatorLayoutFixtures
{
    public const decimal DefaultAmount = 2.50m;
    public const string AmountLabel = "Price of one item in dollars";
    public const string TenLabel = "Ten items";
    public const string HundredLabel = "A hundred items";
    private const decimal MaximumAmount = 1_000_000m;

    public static CalculatorLayoutModel Model { get; } = new(
        "Stack value calculator",
        "Enter the price of one item to see what a stack of them is worth.");

    public static IHtmlContent Formula { get; } = new HtmlString(
        "<p>The value of a stack is the price of one item times the number of items. No fee is included.</p>");

    /// <summary>The names of the properties of <see cref="SampleForm"/>, one per case so every field identifier is unique.</summary>
    public static class Properties
    {
        public const string Desktop = nameof(SampleForm.DesktopAmount);
        public const string Mobile = nameof(SampleForm.MobileAmount);
        public const string FormulaOpen = nameof(SampleForm.FormulaAmount);
    }

    /// <summary>The amount in the query string value, or <see cref="DefaultAmount"/> when it is missing or not usable.</summary>
    public static decimal ReadAmount(string? text) =>
        decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) && amount <= MaximumAmount
            ? amount
            : DefaultAmount;

    /// <summary>The expression of one amount field of <see cref="SampleForm"/> holding <paramref name="amount"/>.</summary>
    public static ModelExpression Expression(IModelMetadataProvider metadataProvider, string propertyName, decimal amount)
    {
        ArgumentNullException.ThrowIfNull(metadataProvider);

        var form = new SampleForm { DesktopAmount = amount, MobileAmount = amount, FormulaAmount = amount };
        var explorer = metadataProvider.GetModelExplorerForType(typeof(SampleForm), form).GetExplorerForProperty(propertyName);
        return new ModelExpression(propertyName, explorer);
    }

    /// <summary>The sample model the style guide cases edit.</summary>
    public sealed class SampleForm
    {
        public decimal DesktopAmount { get; init; }
        public decimal MobileAmount { get; init; }
        public decimal FormulaAmount { get; init; }
    }
}
