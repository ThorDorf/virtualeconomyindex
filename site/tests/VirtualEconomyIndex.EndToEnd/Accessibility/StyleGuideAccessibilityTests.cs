using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Accessibility;

/// <summary>
/// Runs the axe scan with the tags of Web Content Accessibility Guidelines 2.2 level AA (design document section 8) on
/// every style guide page below the index (<c>/style-guide/{kebab-name}/</c>, convention C7 of the DES task file), in the
/// dark and light themes at width 1280, and fails on any violation.
/// </summary>
[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class StyleGuideAccessibilityTests(StyleGuideSiteFixture site)
{
    private const int Width = 1280;
    private static readonly string[] Tags = ["wcag2a", "wcag2aa", "wcag21aa", "wcag22aa"];

    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    public async Task Every_style_guide_page_has_no_accessibility_violation(string theme)
    {
        var catalogue = await site.GetCatalogueAsync();
        var violations = new List<string>();

        foreach (var styleGuidePage in catalogue.Pages.Where(found => found.KebabName.Length > 0))
        {
            await using var context = await site.NewContextAsync(
                Width,
                cookies: new Dictionary<string, string> { [StyleGuideSiteFixture.ThemeCookieName] = theme },
                bypassContentSecurityPolicy: true);
            var page = await context.NewPageAsync();
            await page.GotoAsync(styleGuidePage.Path);

            var result = await page.RunAxe(new AxeRunOptions
            {
                RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Tags] },
            });

            foreach (var violation in result.Violations)
            {
                foreach (var node in violation.Nodes)
                {
                    violations.Add($"{styleGuidePage.Path} ({theme}): {violation.Id} at {node.Target}");
                }
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }
}
