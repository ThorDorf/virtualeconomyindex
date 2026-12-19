using System.Globalization;
using Microsoft.Playwright;

namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>
/// Measures the layout page <c>/style-guide/layout/</c> in a real browser against sections 3.2 and 3.5 of the design
/// document: every rendered advertising slot has the exact creative box of its slot at 375, 768 and 1280 pixels (and a
/// 20 pixel label row on top), a visitor with the cookie <c>advertising-free=1</c> gets no layout box for any slot, the
/// header is 56 pixels tall at every width, and the page content never scrolls sideways at 320 pixels. Each test loads the
/// page once and resizes the viewport, because the application limits one address to 120 page requests a minute and the
/// style guide tests together come close to that.
/// </summary>
[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class LayoutSlotSizeTests(StyleGuideSiteFixture site)
{
    private const string InsideCaseScript = "element => element.closest('[data-style-guide-case]') !== null";

    // Elements whose right edge lies beyond the viewport and that no ancestor clips. The global header is left out: it is
    // wider than 320 pixels itself (see the completion note of DES-025), and its file belongs to DES-021.
    private const string WideElementsScript = """
        () => {
            const limit = document.documentElement.clientWidth + 0.5;
            const isClipped = element => {
                for (let parent = element.parentElement; parent && parent !== document.documentElement; parent = parent.parentElement) {
                    if (getComputedStyle(parent).overflowX !== 'visible') {
                        return true;
                    }
                }
                return false;
            };
            return [...document.querySelectorAll('body *')]
                .filter(element => !element.closest('.site-header') && !isClipped(element) && element.getBoundingClientRect().right > limit)
                .slice(0, 8)
                .map(element => element.tagName.toLowerCase() + '.' + String(element.className).split(' ').join('.') + ' right=' + Math.round(element.getBoundingClientRect().right));
        }
        """;

    private const string LayoutPath = "/style-guide/layout/";
    private const string AdvertisingFreeCookieName = "advertising-free";
    private const double LabelRowHeight = 20;
    private const double HeaderHeight = 56;
    private const double Tolerance = 0.01;

    // Creative box (width, height) per slot below 768, from 768 to 1279 and from 1280 pixels; null when the slot is not shown.
    private static readonly Dictionary<string, ((int Width, int Height)? Narrow, (int Width, int Height)? Medium, (int Width, int Height)? Wide)> ExpectedSizes = new()
    {
        ["leaderboard"] = ((320, 100), (728, 90), (970, 90)),
        ["rail"] = (null, null, (300, 600)),
        ["in-content"] = ((300, 250), (300, 250), (300, 250)),
        ["after-content"] = ((300, 250), (728, 90), (728, 90)),
        ["anchor"] = ((320, 50), null, null),
    };

    private static readonly string[] SlotNames = [.. ExpectedSizes.Keys];

    private static readonly int[] SizeWidths = [375, 768, 1280];

    private static readonly int[] HeaderWidths = [320, 375, 768, 1024, 1280, 1440];

    public static TheoryData<string> VisibleModes { get; } = new() { "house", "network" };

    [Theory]
    [MemberData(nameof(VisibleModes))]
    public async Task Every_rendered_slot_has_exactly_the_creative_size_of_the_design_document(string mode)
    {
        await using var context = await site.NewContextAsync(SizeWidths[0], bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{LayoutPath}?advertising={mode}");

        var failures = new List<string>();
        foreach (var width in SizeWidths)
        {
            await page.SetViewportSizeAsync(width, StyleGuideSiteFixture.ViewportHeight);
            await CheckSlotsAsync(page, mode, width, failures);
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public async Task With_the_advertising_free_cookie_no_slot_has_a_layout_box()
    {
        await using var context = await site.NewContextAsync(
            SizeWidths[0],
            cookies: new Dictionary<string, string> { [AdvertisingFreeCookieName] = "1" },
            bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{LayoutPath}?advertising=network");

        var withBox = new List<string>();
        foreach (var width in SizeWidths)
        {
            await page.SetViewportSizeAsync(width, StyleGuideSiteFixture.ViewportHeight);
            var slots = await page.Locator("[data-advertising-slot]").AllAsync();
            Assert.NotEmpty(slots);
            foreach (var slot in slots)
            {
                if (await slot.BoundingBoxAsync() is { } box)
                {
                    withBox.Add($"{await slot.GetAttributeAsync("data-advertising-slot")} at {width}: {Describe(box)}");
                }
            }
        }

        Assert.True(withBox.Count == 0, string.Join(Environment.NewLine, withBox));
    }

    [Fact]
    public async Task The_header_is_56_pixels_tall_at_every_width()
    {
        await using var context = await site.NewContextAsync(HeaderWidths[0], bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.GotoAsync(LayoutPath);

        var failures = new List<string>();
        foreach (var width in HeaderWidths)
        {
            await page.SetViewportSizeAsync(width, StyleGuideSiteFixture.ViewportHeight);
            var headers = await page.Locator(".site-header").AllAsync();
            Assert.NotEmpty(headers);
            foreach (var header in headers)
            {
                var box = await header.BoundingBoxAsync();
                if (box is null || !Matches(box.Height, HeaderHeight))
                {
                    failures.Add($"The header is {box?.Height.ToString(CultureInfo.InvariantCulture) ?? "not shown"} pixels tall at {width}, expected {HeaderHeight}.");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    /// The page content never reaches beyond the viewport at 320 pixels, with every slot shown. The global header itself is
    /// wider than 320 pixels (its search box and menu button overflow, on every page); that is a defect of <c>DES-021</c>,
    /// whose files this task must not change, so the header is excluded here until a follow-up fixes it and this test
    /// measures the whole page.
    /// </summary>
    [Fact]
    public async Task The_page_content_does_not_scroll_sideways_at_320_pixels()
    {
        await using var context = await site.NewContextAsync(320, bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{LayoutPath}?advertising=network");

        var wide = await page.EvaluateAsync<string[]>(WideElementsScript);

        Assert.True(wide.Length == 0, $"At 320 pixels these elements reach beyond the viewport: {string.Join("; ", wide)}.");
    }

    private static async Task CheckSlotsAsync(IPage page, string mode, int width, List<string> failures)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var slot in await page.Locator("[data-advertising-slot]").AllAsync())
        {
            var name = (await slot.GetAttributeAsync("data-advertising-slot"))!;
            if (!await slot.EvaluateAsync<bool>(InsideCaseScript))
            {
                seen.Add(name);
            }

            var expected = ExpectedFor(name, width);
            var container = await slot.BoundingBoxAsync();
            var creative = await slot.Locator(".advertising-slot__creative").BoundingBoxAsync();
            var label = await slot.Locator(".advertising-slot__label").BoundingBoxAsync();

            if (expected is null)
            {
                if (container is not null || creative is not null)
                {
                    failures.Add($"{name} at {width}: expected no layout box, found {Describe(container)}.");
                }

                continue;
            }

            if (creative is null || container is null || label is null)
            {
                failures.Add($"{name} at {width}: expected {expected.Value.Width} by {expected.Value.Height}, but the slot has no layout box.");
                continue;
            }

            if (!Matches(creative.Width, expected.Value.Width) || !Matches(creative.Height, expected.Value.Height))
            {
                failures.Add($"{name} at {width}: creative box is {Describe(creative)}, expected {expected.Value.Width} by {expected.Value.Height}.");
            }

            if (!Matches(label.Height, LabelRowHeight) || !Matches(container.Height, expected.Value.Height + LabelRowHeight))
            {
                failures.Add($"{name} at {width}: label row is {label.Height} and container height {container.Height}, expected {LabelRowHeight} and {expected.Value.Height + LabelRowHeight}.");
            }
        }

        // The slots of the page skeleton itself (not those inside style guide cases) follow the mode of the page: the house
        // promotion renders all but the anchor (design document section 3.5), a network renders every slot.
        var expectedNames = mode == "house" ? SlotNames.Where(name => name != "anchor").ToArray() : SlotNames;
        foreach (var name in expectedNames.Where(name => !seen.Contains(name)))
        {
            failures.Add($"{name} at {width}: the page skeleton has no such slot in mode {mode}.");
        }

        foreach (var name in seen.Where(name => !expectedNames.Contains(name)))
        {
            failures.Add($"{name} at {width}: the page skeleton renders it in mode {mode}.");
        }
    }

    private static (int Width, int Height)? ExpectedFor(string slot, int viewportWidth)
    {
        var sizes = ExpectedSizes[slot];
        return viewportWidth switch
        {
            < 768 => sizes.Narrow,
            < 1280 => sizes.Medium,
            _ => sizes.Wide,
        };
    }

    private static bool Matches(double actual, double expected) => Math.Abs(actual - expected) <= Tolerance;

    private static string Describe(LocatorBoundingBoxResult? box) => box is null
        ? "no box"
        : string.Create(CultureInfo.InvariantCulture, $"{box.Width} by {box.Height}");
}
