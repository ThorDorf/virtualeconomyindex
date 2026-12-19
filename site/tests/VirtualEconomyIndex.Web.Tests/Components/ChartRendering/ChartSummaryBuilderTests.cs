using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.ChartRendering;

public sealed class ChartSummaryBuilderTests
{
    private const string Subject = "AK-47 | Redline (Field-Tested)";
    private static readonly DateOnly RangeStart = new(2026, 9, 21);

    private readonly ChartSummaryBuilder builder = CreateBuilder();
    private readonly IDisplayFormatter formatter = DisplayFormatterFactory.Create();

    [Fact]
    public void A_rise_says_up_with_the_change_range_low_high_and_source()
    {
        var points = ChartSeriesFactory.Daily(RangeStart, "30", "28.9", "33.1", "31.2");

        var summary = builder.Build(Subject, points, ChartUnit.Currency, ChartRange.NinetyDays, "Skinport", formatter);

        Assert.Equal(
            "AK-47 | Redline (Field-Tested): $31.20, up 4.0% over 90 days, range $28.90 to $33.10. Source: Skinport.",
            summary);
    }

    [Fact]
    public void A_fall_says_down_without_a_minus_sign()
    {
        var points = ChartSeriesFactory.Daily(RangeStart, "31.2", "33.1", "28.9", "30");

        var summary = builder.Build(Subject, points, ChartUnit.Currency, ChartRange.ThirtyDays, "Skinport", formatter);

        Assert.Equal(
            "AK-47 | Redline (Field-Tested): $30.00, down 3.8% over 30 days, range $28.90 to $33.10. Source: Skinport.",
            summary);
    }

    [Fact]
    public void A_change_that_rounds_to_zero_says_unchanged()
    {
        var points = ChartSeriesFactory.Daily(RangeStart, "30", "31", "30.01");

        var summary = builder.Build(Subject, points, ChartUnit.Currency, ChartRange.SevenDays, "Skinport", formatter);

        Assert.Equal(
            "AK-47 | Redline (Field-Tested): $30.01, unchanged over 7 days, range $30.00 to $31.00. Source: Skinport.",
            summary);
    }

    [Fact]
    public void Index_points_are_named_in_the_sentence()
    {
        var points = ChartSeriesFactory.Daily(RangeStart, "1000", "1042.37");

        var summary = builder.Build("VEI CS2 100", points, ChartUnit.IndexPoints, ChartRange.All, "Virtual Economy Index", formatter);

        Assert.Equal(
            "VEI CS2 100: 1,042.37 points, up 4.2% over the full history, range 1,000.00 to 1,042.37. Source: Virtual Economy Index.",
            summary);
    }

    [Fact]
    public void A_series_that_starts_at_zero_leaves_the_change_out()
    {
        var points = ChartSeriesFactory.Daily(RangeStart, "0", "2.5");

        var summary = builder.Build("Spread", points, ChartUnit.Percent, ChartRange.OneYear, "Skinport", formatter);

        Assert.Equal("Spread: 2.5%, range 0.00% to 2.5% over 1 year. Source: Skinport.", summary);
    }

    [Fact]
    public void Points_in_any_order_are_read_by_date()
    {
        var points = ChartSeriesFactory.Daily(RangeStart, "30", "28.9", "33.1", "31.2");
        points.Reverse();

        var summary = builder.Build(Subject, points, ChartUnit.Currency, ChartRange.NinetyDays, "Skinport", formatter);

        Assert.Contains("$31.20, up 4.0%", summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Fewer_than_two_points_are_refused()
    {
        var points = ChartSeriesFactory.Daily(RangeStart, "30");

        Assert.Throws<ArgumentException>(
            () => builder.Build(Subject, points, ChartUnit.Currency, ChartRange.NinetyDays, "Skinport", formatter));
    }

    [Fact]
    public void The_sentence_does_not_depend_on_the_current_culture()
    {
        var points = ChartSeriesFactory.Daily(RangeStart, "1000", "1042.37");
        var originalCulture = CultureInfo.CurrentCulture;
        string summary;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            summary = builder.Build("VEI CS2 100", points, ChartUnit.IndexPoints, ChartRange.All, "Virtual Economy Index", formatter);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        Assert.Contains("1,042.37 points, up 4.2%", summary, StringComparison.Ordinal);
    }

    private static ChartSummaryBuilder CreateBuilder()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath);
        services.AddChartRendering();
        return services.BuildServiceProvider().GetRequiredService<ChartSummaryBuilder>();
    }
}
