using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.RelativeTime;

/// <summary>
/// The RelativeTime script (design document sections 4.1 and 5.4), with the Playwright clock: the text moves on after
/// 60 seconds, and without JavaScript the server values stay.
/// </summary>
[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class RelativeTimeBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/relative-time/";
    private const string MinutesElement = "[data-style-guide-case='relative-time--minutes'] time";
    private const string ServerDateTime = "2026-12-16T14:01:00Z";
    private const string ServerTitle = "16 Dec 2026, 14:01 UTC";

    /// <summary>
    /// The browser clock is installed at the style guide clock, 14:05 UTC, and paused 30 seconds later, so the value is
    /// still four minutes old and the pause lies ahead of the clock however long the page takes to load (pausing at the
    /// install time itself fails with "Cannot fast-forward to the past").
    /// </summary>
    private static readonly DateTime ClockStart = new(2026, 12, 16, 14, 5, 30, DateTimeKind.Utc);
    private const string ClockInstallText = "2026-12-16T14:05:00Z";

    [Fact]
    public async Task With_javascript_the_text_moves_from_four_minutes_to_five_after_sixty_seconds()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.Clock.InstallAsync(new ClockInstallOptions { Time = ClockInstallText });
        await page.GotoAsync(Path);
        await page.Clock.PauseAtAsync(ClockStart);
        var time = page.Locator(MinutesElement);

        Assert.Equal("4 minutes ago", (await time.TextContentAsync())?.Trim());

        await page.Clock.RunForAsync(60_000);

        Assert.Equal("5 minutes ago", (await time.TextContentAsync())?.Trim());
        Assert.Equal(ServerDateTime, await time.GetAttributeAsync("datetime"));
    }

    [Fact]
    public async Task With_javascript_the_title_is_written_in_the_visitor_zone_and_names_the_zone()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.Clock.InstallAsync(new ClockInstallOptions { Time = ClockInstallText });
        await page.GotoAsync(Path);
        await page.Clock.PauseAtAsync(ClockStart);
        var time = page.Locator(MinutesElement);

        var title = await time.GetAttributeAsync("title");

        Assert.NotNull(title);
        Assert.StartsWith("16 Dec 2026, ", title, StringComparison.Ordinal);
        Assert.Null(await time.GetAttributeAsync("aria-live"));
    }

    [Fact]
    public async Task Without_javascript_the_text_datetime_and_title_are_the_server_values()
    {
        await using var context = await site.NewContextAsync(javaScriptEnabled: false);
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);
        var time = page.Locator(MinutesElement);

        Assert.Equal("4 minutes ago", (await time.TextContentAsync())?.Trim());
        Assert.Equal(ServerDateTime, await time.GetAttributeAsync("datetime"));
        Assert.Equal(ServerTitle, await time.GetAttributeAsync("title"));
    }
}
