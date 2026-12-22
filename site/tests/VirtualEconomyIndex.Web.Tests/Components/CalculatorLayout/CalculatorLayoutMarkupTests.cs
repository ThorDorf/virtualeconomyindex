using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.CalculatorLayout;

/// <summary>Markup of the calculator layout style guide cases (convention C6 of the DES task file).</summary>
public sealed class CalculatorLayoutMarkupTests
{
    [Theory]
    [InlineData("calculator-layout--desktop", "DesktopAmount", false)]
    [InlineData("calculator-layout--mobile", "MobileAmount", false)]
    [InlineData("calculator-layout--formula-open", "FormulaAmount", true)]
    public async Task Every_case_has_a_get_form_with_a_result_for_the_default_input(string caseName, string fieldName, bool formulaOpen)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "calculator-layout");

        var example = document.Case(caseName);

        var form = Assert.Single(example.QuerySelectorAll("form.calculator[method=get][data-enhance=calculator]"));
        Assert.Equal("2.50", form.QuerySelector($"input[name={fieldName}]")!.GetAttribute("value"));
        Assert.Equal(["$25.00", "$250.00"], form.QuerySelectorAll("output .calculator__answer-value, output .calculator__facts dd").Select(value => value.TextContent.Trim()).ToArray());
        Assert.Equal(formulaOpen, example.QuerySelector("details.calculator__formula")!.HasAttribute("open"));
        Assert.True(example.QuerySelector("button[data-enhance=copy-link]")!.HasAttribute("hidden"));
    }

    [Theory]
    [InlineData(null, "2.50")]
    [InlineData("", "2.50")]
    [InlineData("four", "2.50")]
    [InlineData("-1", "2.50")]
    [InlineData("99999999", "2.50")]
    [InlineData("4", "4")]
    [InlineData("0.75", "0.75")]
    public void The_fixture_amount_falls_back_to_the_default(string? text, string expected)
    {
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), CalculatorLayoutFixtures.ReadAmount(text));
    }
}
