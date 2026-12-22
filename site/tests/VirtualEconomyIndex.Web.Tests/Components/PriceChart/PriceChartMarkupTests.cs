using System.Globalization;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.PriceChart;

/// <summary>Markup of the PriceChart style guide cases (convention C6 of the DES task file).</summary>
public sealed class PriceChartMarkupTests
{
    [Theory]
    [InlineData("price-chart--ninety-days", PriceChartFixtures.NinetyDaysSummary)]
    [InlineData("price-chart--seven-days", PriceChartFixtures.SevenDaysSummary)]
    [InlineData("price-chart--locked-ranges", PriceChartFixtures.NinetyDaysSummary)]
    [InlineData("price-chart--index-points-unit", PriceChartFixtures.IndexPointsSummary)]
    [InlineData("price-chart--percent-unit", PriceChartFixtures.PercentSummary)]
    [InlineData("price-chart--four-hundred-points", PriceChartFixtures.FourHundredPointsSummary)]
    [InlineData("price-chart--sub-cent-values", PriceChartFixtures.SubCentValuesSummary)]
    [InlineData("price-chart--data-table-open", PriceChartFixtures.SevenDaysSummary)]
    public async Task The_svg_is_an_image_labelled_with_the_printed_summary(string caseName, string summary)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");
        var stage = document.Case(caseName);

        var svg = Assert.Single(stage.QuerySelectorAll("svg.price-chart__plot"));
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal(summary, svg.GetAttribute("aria-label"));
        Assert.Equal(summary, stage.QuerySelector("p.price-chart__summary")?.TextContent.Trim());
        Assert.Equal("0 0 1000 300", svg.GetAttribute("viewBox"));
        Assert.Single(svg.QuerySelectorAll("path.price-chart__line"));
        Assert.Single(svg.QuerySelectorAll("path.price-chart__area"));
        Assert.NotEmpty(svg.QuerySelectorAll("line.price-chart__grid"));
        Assert.Empty(stage.QuerySelectorAll("script"));
    }

    [Fact]
    public async Task The_figure_has_the_chart_id_and_no_enhance_attribute()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");

        var figure = Assert.Single(document.Case("price-chart--ninety-days").QuerySelectorAll("figure.price-chart"));

        Assert.Equal("chart", figure.Id);
        Assert.Equal(PriceChartFixtures.SeriesUrl, figure.GetAttribute("data-series-url"));
        Assert.Null(figure.GetAttribute("data-enhance"));
        Assert.Null(document.Case("price-chart--seven-days").QuerySelector("figure.price-chart")?.GetAttribute("data-series-url"));
    }

    [Fact]
    public async Task Axes_are_svg_labels_positioned_by_percent_and_hidden_from_assistive_technology()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");
        var stage = document.Case("price-chart--ninety-days");

        var valueItems = stage.QuerySelectorAll("svg.price-chart__axis--value > text");
        var timeItems = stage.QuerySelectorAll("svg.price-chart__axis--time > text");

        Assert.InRange(valueItems.Length, 4, 5); // The label under the last-value marker is left out.
        Assert.Equal(5, timeItems.Length);
        Assert.All(valueItems, item => Assert.Matches(@"^[0-9.]+%$", item.GetAttribute("y")));
        Assert.All(timeItems, item => Assert.Matches(@"^[0-9.]+%$", item.GetAttribute("x")));
        Assert.All(stage.QuerySelectorAll("svg.price-chart__axis"), axis => Assert.Equal("true", axis.GetAttribute("aria-hidden")));
        Assert.Single(stage.QuerySelectorAll("circle.price-chart__dot"));
        Assert.Equal("$31.20", stage.QuerySelector("text.price-chart__last-label")?.TextContent);
    }

    [Fact]
    public async Task The_default_range_link_is_the_bare_url_and_every_open_link_ends_in_the_chart_fragment()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");

        var links = document.Case("price-chart--ninety-days").QuerySelectorAll("nav.range-buttons > a");

        Assert.Equal(5, links.Length);
        Assert.All(links, link => Assert.EndsWith("#chart", link.GetAttribute("href"), StringComparison.Ordinal));
        Assert.Equal(["7 days", "30 days", "90 days", "1 year", "All"], links.Select(link => link.TextContent.Trim()));
        Assert.Contains("range=7-days#chart", links[0].GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("range=30-days#chart", links[1].GetAttribute("href"), StringComparison.Ordinal);
        Assert.DoesNotContain("range=", links[2].GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("range=1-year#chart", links[3].GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("range=all#chart", links[4].GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal("true", links[2].GetAttribute("aria-current"));
        Assert.Equal(1, links.Count(link => link.HasAttribute("aria-current")));
    }

    [Fact]
    public async Task A_locked_range_links_to_pricing_with_the_lock_icon_and_hidden_text()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");
        var stage = document.Case("price-chart--locked-ranges");

        var links = stage.QuerySelectorAll("nav.range-buttons > a");
        var locked = links.Where(link => link.ClassList.Contains("range-buttons__locked")).ToList();

        Assert.Equal(2, locked.Count);
        Assert.All(locked, link =>
        {
            Assert.Equal("/pricing/", link.GetAttribute("href"));
            Assert.NotNull(link.QuerySelector("svg"));
            Assert.Equal("(Plus)", link.QuerySelector(".visually-hidden")?.TextContent);
        });
        Assert.Equal(["1 year", "All"], locked.Select(link => link.TextContent.Replace("(Plus)", string.Empty, StringComparison.Ordinal).Trim()));
        Assert.DoesNotContain(links.Where(link => !link.ClassList.Contains("range-buttons__locked")), link => link.QuerySelector("svg") is not null);
    }

    [Fact]
    public async Task No_value_of_a_locked_range_is_in_the_markup()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");
        var stage = document.Case("price-chart--locked-ranges");

        // The page passes only the closes of the open range, so the table has at most the 90 rows of that range and the
        // earliest date shown is the first of those 90 days.
        var rows = stage.QuerySelectorAll("details.price-chart__data tbody tr");
        var earliest = PriceChartFixtures.LastDate.AddDays(-89).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        Assert.Equal(90, rows.Length);
        Assert.Contains($"datetime=\"{earliest}\"", stage.InnerHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(PriceChartFixtures.LastDate.AddDays(-90).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), stage.InnerHtml, StringComparison.Ordinal);
        Assert.Null(stage.QuerySelector("[data-series-url]"));
    }

    [Fact]
    public async Task The_data_table_is_compact_with_the_columns_date_close_and_source()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");

        var details = Assert.Single(document.Case("price-chart--seven-days").QuerySelectorAll("details.price-chart__data"));
        var headers = details.QuerySelectorAll("thead th").Select(header => header.TextContent.Trim()).ToList();

        Assert.False(details.HasAttribute("open"));
        Assert.Equal(["Date", "Close", "Source"], headers);
        Assert.Equal(7, details.QuerySelectorAll("tbody tr").Length);
        Assert.NotNull(details.QuerySelector("table.data-table--compact, .data-table--compact"));
        Assert.Contains("Observed", details.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_data_table_open_case_shows_the_details_open()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");

        var details = document.Case("price-chart--data-table-open").QuerySelector("details.price-chart__data");

        Assert.True(details?.HasAttribute("open"));
    }

    [Fact]
    public async Task At_most_ninety_rows_are_listed_for_a_thousand_closes_and_the_plot_has_at_most_four_hundred_points()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");
        var stage = document.Case("price-chart--four-hundred-points");

        var path = stage.QuerySelector("path.price-chart__line")?.GetAttribute("d") ?? string.Empty;
        var segments = path.Split(['M', 'L'], StringSplitOptions.RemoveEmptyEntries).Length;

        Assert.Equal(400, segments);
        Assert.Equal(90, stage.QuerySelectorAll("details.price-chart__data tbody tr").Length);
    }

    [Fact]
    public async Task Currency_percent_and_index_cases_format_the_last_value_by_unit()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");

        var index = document.Case("price-chart--index-points-unit").QuerySelector("text.price-chart__last-label")?.TextContent;
        var percent = document.Case("price-chart--percent-unit").QuerySelector("text.price-chart__last-label")?.TextContent;
        var cents = document.Case("price-chart--sub-cent-values").QuerySelector("text.price-chart__last-label")?.TextContent;

        Assert.Contains("1,084.2", index, StringComparison.Ordinal);
        Assert.Contains("%", percent, StringComparison.Ordinal);
        Assert.StartsWith("$0.0", cents, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_empty_case_shows_the_empty_state_inside_a_frame_and_no_svg()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");
        var stage = document.Case("price-chart--empty");

        var frame = Assert.Single(stage.QuerySelectorAll("div.price-chart__frame"));

        Assert.Equal("empty", frame.GetAttribute("data-state"));
        Assert.Contains("Not enough price history yet", frame.TextContent, StringComparison.Ordinal);
        Assert.Contains("This chart appears after 2 days of data.", frame.TextContent, StringComparison.Ordinal);
        Assert.Empty(stage.QuerySelectorAll("svg.price-chart__plot"));
        Assert.Empty(stage.QuerySelectorAll("details"));
        Assert.Equal(5, stage.QuerySelectorAll("nav.range-buttons > a").Length);
    }

    [Fact]
    public async Task The_frame_has_the_same_class_in_the_empty_and_the_filled_case_so_the_height_rule_is_shared()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "price-chart");

        var empty = document.Case("price-chart--empty").QuerySelector("div.price-chart__frame");
        var filled = document.Case("price-chart--ninety-days").QuerySelector("div.price-chart__frame");

        Assert.NotNull(empty);
        Assert.NotNull(filled);

        var css = await File.ReadAllTextAsync(Path.Combine(FindRepositoryRoot(), "site", "src", "VirtualEconomyIndex.Web", "Styles", "components", "price-chart.css"));
        Assert.Contains("height: var(--price-chart-frame-height);", css, StringComparison.Ordinal);
        Assert.Contains("--price-chart-frame-height: 320px;", css, StringComparison.Ordinal);
        Assert.Contains("--price-chart-frame-height: 240px;", css, StringComparison.Ordinal);
        Assert.Contains("vector-effect: non-scaling-stroke", css, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CLAUDE.md")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
