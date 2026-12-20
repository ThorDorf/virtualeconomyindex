using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.FreshnessBadge;

/// <summary>Markup of every FreshnessBadge case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class FreshnessBadgeMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("freshness-badge--fresh", "fresh")]
    [InlineData("freshness-badge--fresh-without-time", "fresh")]
    [InlineData("freshness-badge--ageing", "ageing")]
    [InlineData("freshness-badge--ageing-without-time", "ageing")]
    [InlineData("freshness-badge--stale", "stale")]
    [InlineData("freshness-badge--stale-without-time", "stale")]
    public async Task Every_case_has_the_level_modifier_and_a_hidden_dot(string caseName, string level)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var badge = document.Case(caseName).QuerySelector(".freshness-badge")!;

        Assert.Contains("freshness-badge--" + level, badge.ClassList);
        Assert.Equal("true", badge.QuerySelector(".freshness-badge__dot")?.GetAttribute("aria-hidden"));
    }

    [Theory]
    [InlineData("freshness-badge--stale")]
    [InlineData("freshness-badge--stale-without-time")]
    public async Task The_stale_cases_show_the_word_Stale_and_the_relative_time(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var badge = document.Case(caseName).QuerySelector(".freshness-badge")!;

        Assert.Equal("Stale", badge.QuerySelector(".freshness-badge__word")?.TextContent);
        Assert.Null(badge.QuerySelector(".visually-hidden"));
        Assert.Equal("9 hours ago", badge.QuerySelector("time.relative-time")?.TextContent.Trim());
    }

    [Theory]
    [InlineData("freshness-badge--fresh", "4 minutes ago")]
    [InlineData("freshness-badge--ageing", "40 minutes ago")]
    public async Task Fresh_and_ageing_with_time_print_the_relative_time_and_no_word(string caseName, string relativeText)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var badge = document.Case(caseName).QuerySelector(".freshness-badge")!;

        Assert.Equal(relativeText, badge.QuerySelector("time.relative-time")?.TextContent.Trim());
        Assert.Null(badge.QuerySelector(".freshness-badge__word"));
    }

    [Theory]
    [InlineData("freshness-badge--fresh-without-time", "Fresh")]
    [InlineData("freshness-badge--ageing-without-time", "Ageing")]
    public async Task Without_time_fresh_and_ageing_print_a_visually_hidden_word_so_colour_is_never_the_only_signal(string caseName, string word)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        var badge = document.Case(caseName).QuerySelector(".freshness-badge")!;

        Assert.Equal(word, badge.QuerySelector(".visually-hidden")?.TextContent);
        Assert.Null(badge.QuerySelector("time"));
    }

    [Theory]
    [InlineData("freshness-badge--fresh")]
    [InlineData("freshness-badge--fresh-without-time")]
    public async Task The_fresh_cases_carry_the_change_palette(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "freshness-badge");

        Assert.Equal("change", document.Case(caseName).GetAttribute("data-style-guide-palette"));
    }
}
