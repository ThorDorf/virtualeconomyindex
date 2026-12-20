using VirtualEconomyIndex.Web.Components.SparklineRendering;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Sparkline;

/// <summary>Markup of the sparkline style guide cases (convention C6 of the DES task file).</summary>
public sealed class SparklineMarkupTests
{
    [Theory]
    [InlineData("sparkline--gain", "gain")]
    [InlineData("sparkline--loss", "loss")]
    [InlineData("sparkline--neutral", "neutral")]
    [InlineData("sparkline--flat", "neutral")]
    [InlineData("sparkline--thirty-points", "gain")]
    [InlineData("sparkline--custom-size", "gain")]
    [InlineData("sparkline--beside-percentage", "gain")]
    public async Task Every_drawn_case_is_one_hidden_svg_with_one_polyline_and_no_title_or_fill(string caseName, string modifier)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sparkline");

        var svg = Assert.Single(document.Case(caseName).QuerySelectorAll("svg.sparkline"));
        Assert.True(svg.ClassList.Contains($"sparkline--{modifier}"));
        Assert.False(svg.ClassList.Contains("sparkline--empty"));
        Assert.Equal("true", svg.GetAttribute("aria-hidden"));
        Assert.Equal("false", svg.GetAttribute("focusable"));
        Assert.Null(svg.QuerySelector("title"));
        Assert.Null(svg.GetAttribute("fill"));
        Assert.Empty(svg.QuerySelectorAll("script"));

        var polyline = Assert.Single(svg.QuerySelectorAll("polyline.sparkline__line"));
        Assert.False(string.IsNullOrWhiteSpace(polyline.GetAttribute("points")));
        Assert.Null(polyline.GetAttribute("fill"));
    }

    [Theory]
    [InlineData("sparkline--gain", 120, 32)]
    [InlineData("sparkline--loss", 120, 32)]
    [InlineData("sparkline--neutral", 120, 32)]
    [InlineData("sparkline--flat", 120, 32)]
    [InlineData("sparkline--thirty-points", 120, 32)]
    [InlineData("sparkline--custom-size", 60, 16)]
    [InlineData("sparkline--beside-percentage", 120, 32)]
    public async Task Each_svg_has_its_size_as_attributes_and_as_its_viewBox(string caseName, int width, int height)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sparkline");

        var svg = document.Case(caseName).QuerySelector("svg.sparkline");

        Assert.NotNull(svg);
        Assert.Equal(width.ToString(System.Globalization.CultureInfo.InvariantCulture), svg.GetAttribute("width"));
        Assert.Equal(height.ToString(System.Globalization.CultureInfo.InvariantCulture), svg.GetAttribute("height"));
        Assert.Equal(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"0 0 {width} {height}"), svg.GetAttribute("viewBox"));
    }

    [Theory]
    [InlineData("sparkline--gain", "Gain")]
    [InlineData("sparkline--loss", "Loss")]
    [InlineData("sparkline--neutral", "Neutral")]
    [InlineData("sparkline--thirty-points", "ThirtyPoints")]
    public async Task The_points_are_exactly_the_renderer_output_for_the_fixture(string caseName, string fixtureName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sparkline");
        var series = fixtureName switch
        {
            "Gain" => SparklineFixtures.Gain,
            "Loss" => SparklineFixtures.Loss,
            "Neutral" => SparklineFixtures.Neutral,
            _ => SparklineFixtures.ThirtyPoints,
        };

        var polyline = document.Case(caseName).QuerySelector("polyline.sparkline__line");

        Assert.Equal(SparklineRenderer.Render(series).PolylinePoints, polyline?.GetAttribute("points"));
    }

    [Fact]
    public async Task A_flat_series_is_drawn_at_mid_height()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sparkline");

        var points = document.Case("sparkline--flat").QuerySelector("polyline")?.GetAttribute("points") ?? string.Empty;
        var pairs = points.Split(' ');

        Assert.Equal(7, pairs.Length);
        Assert.All(pairs, pair => Assert.EndsWith(",16", pair, StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_thirty_point_case_has_thirty_coordinate_pairs()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sparkline");

        var points = document.Case("sparkline--thirty-points").QuerySelector("polyline")?.GetAttribute("points") ?? string.Empty;

        Assert.Equal(30, points.Split(' ').Length);
    }

    [Fact]
    public async Task The_empty_case_is_one_centred_dash_and_no_polyline()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sparkline");

        var svg = document.Case("sparkline--empty").QuerySelector("svg.sparkline");

        Assert.NotNull(svg);
        Assert.True(svg.ClassList.Contains("sparkline--empty"));
        Assert.Equal("true", svg.GetAttribute("aria-hidden"));
        Assert.Null(svg.QuerySelector("title"));
        Assert.Empty(svg.QuerySelectorAll("polyline"));

        var dash = Assert.Single(svg.QuerySelectorAll("line.sparkline__dash"));
        Assert.Equal("52", dash.GetAttribute("x1"));
        Assert.Equal("68", dash.GetAttribute("x2"));
        Assert.Equal("16", dash.GetAttribute("y1"));
        Assert.Equal("16", dash.GetAttribute("y2"));
    }

    [Fact]
    public async Task The_beside_percentage_case_shows_the_percentage_next_to_the_svg()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sparkline");

        var stage = document.Case("sparkline--beside-percentage");
        var number = Assert.Single(stage.QuerySelectorAll(".numeric"));

        Assert.Equal("+2.9%", number.TextContent);
        Assert.NotNull(stage.QuerySelector("svg.sparkline"));
    }

    [Theory]
    [InlineData("sparkline--gain")]
    [InlineData("sparkline--loss")]
    public async Task Gain_and_loss_cases_carry_the_change_palette_marker(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sparkline");

        var section = document.Document.QuerySelector($"section[data-style-guide-case='{caseName}']");

        Assert.Equal("change", section?.GetAttribute("data-style-guide-palette"));
    }
}
