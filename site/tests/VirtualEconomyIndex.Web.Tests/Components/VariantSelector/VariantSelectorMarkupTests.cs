using AngleSharp.Dom;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.VariantSelector;

/// <summary>Markup of every VariantSelector case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class VariantSelectorMarkupTests : IDisposable
{
    private static readonly string[] ExteriorNames = ["Factory New", "Minimal Wear", "Field-Tested", "Well-Worn", "Battle-Scarred"];

    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    private static IElement FirstTable(IElement stage) => stage.QuerySelector("table.variant-selector:not(.variant-selector--stacked)")!;

    private static IElement StackedTable(IElement stage) => stage.QuerySelector("table.variant-selector.variant-selector--stacked")!;

    [Theory]
    [InlineData("variant-selector--all-fifteen")]
    [InlineData("variant-selector--normal-only")]
    [InlineData("variant-selector--current-variant")]
    [InlineData("variant-selector--unavailable-cells")]
    [InlineData("variant-selector--stacked-mobile")]
    [InlineData("variant-selector--seven-digit-price")]
    [InlineData("variant-selector--hover")]
    [InlineData("variant-selector--focus")]
    public async Task Every_case_has_both_tables_with_the_caption_and_scoped_headers(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var stage = document.Case(caseName);

        Assert.Equal(2, stage.QuerySelectorAll("table.variant-selector").Length);
        foreach (var table in new[] { FirstTable(stage), StackedTable(stage) })
        {
            Assert.Equal("Prices by exterior and quality", table.QuerySelector(":scope > caption")?.TextContent);
            Assert.All(table.QuerySelectorAll("thead th"), header => Assert.Equal("col", header.GetAttribute("scope")));
            Assert.All(table.QuerySelectorAll("tbody th"), header => Assert.Equal("row", header.GetAttribute("scope")));
        }
    }

    [Fact]
    public async Task The_first_table_has_the_five_exteriors_in_full_as_column_headers_and_one_row_per_quality()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var table = FirstTable(document.Case("variant-selector--all-fifteen"));

        Assert.Equal(ExteriorNames, table.QuerySelectorAll("thead th").Skip(1).Select(header => header.TextContent));
        Assert.Equal(["Normal", "StatTrak", "Souvenir"], table.QuerySelectorAll("tbody th").Select(header => header.TextContent));
        Assert.All(table.QuerySelectorAll("tbody tr"), row => Assert.Equal(5, row.QuerySelectorAll("td").Length));
        Assert.Equal(15, table.QuerySelectorAll("td a[href]").Length);
    }

    [Fact]
    public async Task The_stacked_table_is_the_transposed_table_with_exteriors_as_rows_and_qualities_as_columns()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var table = StackedTable(document.Case("variant-selector--all-fifteen"));

        Assert.Equal(["Normal", "StatTrak", "Souvenir"], table.QuerySelectorAll("thead th").Skip(1).Select(header => header.TextContent));
        Assert.Equal(ExteriorNames, table.QuerySelectorAll("tbody th").Select(header => header.TextContent));
        Assert.Equal(15, table.QuerySelectorAll("td a[href]").Length);
        Assert.Equal(
            FirstTable(document.Case("variant-selector--all-fifteen")).QuerySelectorAll("td a").Select(link => link.GetAttribute("href")).Order(),
            table.QuerySelectorAll("td a").Select(link => link.GetAttribute("href")).Order());
    }

    [Fact]
    public async Task Rows_without_any_variant_are_absent_from_both_tables()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var stage = document.Case("variant-selector--normal-only");

        Assert.Equal(["Normal"], FirstTable(stage).QuerySelectorAll("tbody th").Select(header => header.TextContent));
        Assert.Equal(["Normal"], StackedTable(stage).QuerySelectorAll("thead th").Skip(1).Select(header => header.TextContent));
        Assert.Equal(5, StackedTable(stage).QuerySelectorAll("tbody tr").Length);
    }

    [Fact]
    public async Task Each_price_is_a_link_to_its_variant_page_with_the_numeric_class()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var link = FirstTable(document.Case("variant-selector--all-fifteen")).QuerySelector("tbody tr:first-child td:first-of-type a");

        Assert.Equal("/cs2/ak-47-redline/factory-new/", link?.GetAttribute("href"));
        Assert.Equal("$84.50", link?.QuerySelector(":scope > span.numeric")?.TextContent);
    }

    [Theory]
    [InlineData("variant-selector--current-variant")]
    [InlineData("variant-selector--stacked-mobile")]
    public async Task Exactly_one_cell_per_table_is_current_and_it_is_the_current_variant(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var stage = document.Case(caseName);

        foreach (var table in new[] { FirstTable(stage), StackedTable(stage) })
        {
            var current = table.QuerySelectorAll("[aria-current]");
            var link = Assert.Single(current);
            Assert.Equal("page", link.GetAttribute("aria-current"));
            Assert.Equal("a", link.LocalName);
            Assert.Equal(VariantSelectorFixtures.CurrentVariantUrl, link.GetAttribute("href"));
        }
    }

    [Fact]
    public async Task Without_a_current_variant_no_cell_is_current()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        Assert.Empty(document.Case("variant-selector--all-fifteen").QuerySelectorAll("[aria-current]"));
    }

    [Fact]
    public async Task Unavailable_cells_print_a_dash_with_a_name_and_no_link()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var table = FirstTable(document.Case("variant-selector--unavailable-cells"));

        var unavailable = table.QuerySelectorAll("td.variant-selector__cell--unavailable");
        Assert.Equal(3, unavailable.Length);
        Assert.All(unavailable, cell =>
        {
            Assert.Equal("\u2014", cell.TextContent.Trim());
            Assert.Equal("Not available", cell.GetAttribute("aria-label"));
            Assert.Empty(cell.QuerySelectorAll("a"));
        });
        Assert.Equal(7, table.QuerySelectorAll("td a[href]").Length);
    }

    [Fact]
    public async Task An_available_variant_without_a_price_prints_the_missing_value_inside_its_link()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var link = FirstTable(document.Case("variant-selector--unavailable-cells")).QuerySelector("tbody tr:last-child td:last-of-type a");

        Assert.NotNull(link?.QuerySelector("span.missing-value"));
        Assert.Equal("No data", link.QuerySelector("span.visually-hidden")?.TextContent);
    }

    [Fact]
    public async Task A_seven_digit_price_is_printed_in_full_in_both_tables()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        var stage = document.Case("variant-selector--seven-digit-price");

        Assert.Contains(FirstTable(stage).QuerySelectorAll("td a span.numeric"), price => price.TextContent == "$1,234,568");
        Assert.Contains(StackedTable(stage).QuerySelectorAll("td a span.numeric"), price => price.TextContent == "$1,234,568");
    }

    [Fact]
    public async Task The_forced_state_cases_carry_the_forced_state_attribute_on_the_stage()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "variant-selector");

        Assert.Equal("hover", document.Case("variant-selector--hover").QuerySelector(".style-guide-case__stage")?.GetAttribute("data-force-state") ?? document.Case("variant-selector--hover").GetAttribute("data-force-state"));
        Assert.Equal("focus", document.Case("variant-selector--focus").QuerySelector(".style-guide-case__stage")?.GetAttribute("data-force-state") ?? document.Case("variant-selector--focus").GetAttribute("data-force-state"));
    }
}
