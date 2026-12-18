using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

public sealed class StyleGuideExampleCatalogueTests
{
    [Theory]
    [InlineData("PriceDisplay", "price-display")]
    [InlineData("MarketplaceComparisonTable", "marketplace-comparison-table")]
    [InlineData("Tabs", "tabs")]
    public void The_kebab_name_puts_a_hyphen_before_each_capital_letter_after_the_first(string name, string expected)
    {
        Assert.Equal(expected, StyleGuideExample.ToKebabName(name));
    }

    [Fact]
    public void An_example_view_path_gives_name_kebab_name_and_path()
    {
        var example = StyleGuideExample.FromViewPath("/Pages/StyleGuide/Examples/_PriceDisplay.cshtml");

        Assert.Equal(new StyleGuideExample("PriceDisplay", "price-display", "/Pages/StyleGuide/Examples/_PriceDisplay.cshtml"), example);
    }

    [Theory]
    [InlineData("/Pages/StyleGuide/Index.cshtml")]
    [InlineData("/Pages/StyleGuide/Examples/PriceDisplay.cshtml")]
    [InlineData("/Pages/StyleGuide/Examples/_PriceDisplay.cs")]
    [InlineData("/Pages/StyleGuide/Examples/Nested/_PriceDisplay.cshtml")]
    [InlineData("/Pages/StyleGuide/Examples/_.cshtml")]
    [InlineData("/Pages/Shared/_Layout.cshtml")]
    public void Other_view_paths_are_not_examples(string viewPath)
    {
        Assert.Null(StyleGuideExample.FromViewPath(viewPath));
    }

    [Fact]
    public void The_catalogue_finds_compiled_examples_sorted_by_name_and_looks_them_up_by_kebab_name()
    {
        using var factory = new StyleGuideApplicationFactory(includeProbeExamples: true);
        var catalogue = factory.Services.GetRequiredService<IStyleGuideExampleCatalogue>();

        Assert.Contains(catalogue.Examples, example => example.Name == "Probe" && example.KebabName == "probe");
        Assert.Equal(catalogue.Examples.OrderBy(example => example.Name, StringComparer.Ordinal).Select(example => example.Name),
            catalogue.Examples.Select(example => example.Name));
        Assert.Equal("Probe", catalogue.Find("probe")?.Name);
        Assert.Null(catalogue.Find("missing"));
    }
}
