using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.RelativeTime;

/// <summary>Markup of every RelativeTime case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class RelativeTimeMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "relative-time--just-now",
        "relative-time--minutes",
        "relative-time--hours",
        "relative-time--days",
        "relative-time--older-than-seven-days",
        "relative-time--with-prefix",
    ];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "relative-time");

        foreach (var caseName in CaseNames)
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Fact]
    public async Task Fixed_clock_value_renders_four_minutes_ago_with_server_datetime_and_title()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "relative-time");

        var time = document.Case("relative-time--minutes").QuerySelector("time");

        Assert.NotNull(time);
        Assert.Equal("relative-time", time.GetAttribute("class"));
        Assert.Equal("2026-12-16T14:01:00Z", time.GetAttribute("datetime"));
        Assert.Equal("16 Dec 2026, 14:01 UTC", time.GetAttribute("title"));
        Assert.Equal("relative-time", time.GetAttribute("data-enhance"));
        Assert.Equal("4 minutes ago", time.TextContent.Trim());
    }

    [Theory]
    [InlineData("relative-time--just-now", "just now")]
    [InlineData("relative-time--minutes", "4 minutes ago")]
    [InlineData("relative-time--hours", "3 hours ago")]
    [InlineData("relative-time--days", "2 days ago")]
    [InlineData("relative-time--older-than-seven-days", "8 Dec 2026")]
    public async Task Each_age_prints_its_phrase(string caseName, string expectedText)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "relative-time");

        var time = document.Case(caseName).QuerySelector("time");

        Assert.NotNull(time);
        Assert.Equal(expectedText, time.TextContent.Trim());
        Assert.Null(time.QuerySelector(".relative-time__prefix"));
    }

    [Fact]
    public async Task Every_time_element_has_a_datetime_in_iso_8601_and_the_script_hook()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "relative-time");

        var times = document.Document.QuerySelectorAll("time.relative-time");

        Assert.Equal(CaseNames.Length, times.Length);
        foreach (var time in times)
        {
            Assert.Matches(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$", time.GetAttribute("datetime") ?? string.Empty);
            Assert.Equal("relative-time", time.GetAttribute("data-enhance"));
        }
    }

    [Fact]
    public async Task Prefix_is_printed_in_its_own_span_before_the_relative_time()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "relative-time");

        var time = document.Case("relative-time--with-prefix").QuerySelector("time");

        Assert.NotNull(time);
        Assert.Equal("Updated", time.QuerySelector("span.relative-time__prefix")?.TextContent);
        Assert.Equal("Updated 4 minutes ago", time.TextContent.Trim());
    }

    [Fact]
    public async Task The_script_data_carries_every_phrase_of_section_5_4()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "relative-time");

        var time = document.Case("relative-time--minutes").QuerySelector("time");

        Assert.NotNull(time);
        Assert.Equal("just now", time.GetAttribute("data-just-now"));
        Assert.Equal("1 minute ago", time.GetAttribute("data-minutes-one"));
        Assert.Equal("{0} minutes ago", time.GetAttribute("data-minutes-many"));
        Assert.Equal("1 hour ago", time.GetAttribute("data-hours-one"));
        Assert.Equal("{0} hours ago", time.GetAttribute("data-hours-many"));
        Assert.Equal("1 day ago", time.GetAttribute("data-days-one"));
        Assert.Equal("{0} days ago", time.GetAttribute("data-days-many"));
        Assert.Equal("16 Dec 2026", time.GetAttribute("data-date"));
    }
}
