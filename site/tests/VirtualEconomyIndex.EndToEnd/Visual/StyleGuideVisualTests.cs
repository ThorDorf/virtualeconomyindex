using System.Globalization;
using Microsoft.Playwright;

namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>
/// Screenshots the stage of every style guide case and compares it with its committed baseline
/// <c>Visual/Baselines/{pageKebabName}/{caseName}.{theme}.{width}.png</c> (design document section 10.2). The matrix is
/// widths 375 and 1280 in the dark and light themes, plus the cases marked with the change palette in the dark theme
/// with the blue-orange palette at 1280. <c>UPDATE_VISUAL_BASELINES=true</c> writes baselines instead of comparing (only
/// <c>infrastructure/update-visual-baselines.sh</c> sets it); <c>VISUAL_TEST_COMPONENT</c> limits the run to one page.
/// </summary>
[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class StyleGuideVisualTests(StyleGuideSiteFixture site)
{
    public const string UpdateBaselinesVariableName = "UPDATE_VISUAL_BASELINES";
    public const string ComponentVariableName = "VISUAL_TEST_COMPONENT";
    public const string BlueOrangeThemeLabel = "dark-blue-orange";

    private const string DisableMotionStyle = """
        *, *::before, *::after {
            animation: none !important;
            transition: none !important;
            scroll-behavior: auto !important;
        }
        """;

    // A constructed style sheet, which no content security policy blocks.
    private const string AdoptStyleSheetScript = """
        css => {
            const sheet = new CSSStyleSheet();
            sheet.replaceSync(css);
            document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
        }
        """;

    /// <summary>Theme label and viewport width of each run of the matrix.</summary>
    public static TheoryData<string, int> Matrix { get; } = new()
    {
        { "dark", 375 },
        { "dark", 1280 },
        { "light", 375 },
        { "light", 1280 },
        { BlueOrangeThemeLabel, 1280 },
    };

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task Every_style_guide_case_matches_its_baseline(string themeLabel, int width)
    {
        var updateBaselines = string.Equals(Environment.GetEnvironmentVariable(UpdateBaselinesVariableName), "true", StringComparison.Ordinal);
        var component = Environment.GetEnvironmentVariable(ComponentVariableName);
        var catalogue = await site.GetCatalogueAsync();

        var cases = catalogue.Cases
            .Where(found => string.IsNullOrEmpty(component) || string.Equals(found.PageKebabName, component, StringComparison.Ordinal))
            .Where(found => themeLabel != BlueOrangeThemeLabel || found.UsesChangePalette)
            .ToList();

        var failures = new List<string>();
        foreach (var pageCases in cases.GroupBy(found => found.PageKebabName))
        {
            await using var context = await site.NewContextAsync(width, cookies: CookiesFor(themeLabel), bypassContentSecurityPolicy: true);
            var page = await context.NewPageAsync();
            await page.GotoAsync($"{StyleGuideCaseDiscovery.IndexPath}{pageCases.Key}/");
            await page.EvaluateAsync(AdoptStyleSheetScript, DisableMotionStyle);
            await page.EvaluateAsync("() => document.fonts.ready.then(() => true)");

            var expectedTheme = themeLabel == BlueOrangeThemeLabel ? "dark" : themeLabel;
            var appliedTheme = await page.EvaluateAsync<string?>("() => document.documentElement.getAttribute('data-theme')");
            if (appliedTheme != expectedTheme)
            {
                failures.Add($"/style-guide/{pageCases.Key}/: the head script applied theme '{appliedTheme}' instead of '{expectedTheme}'.");
                continue;
            }

            foreach (var found in pageCases)
            {
                var stage = page.Locator($"[data-style-guide-case=\"{found.CaseName}\"] > .style-guide-case__stage");
                var actual = await stage.ScreenshotAsync(new LocatorScreenshotOptions
                {
                    Animations = ScreenshotAnimations.Disabled,
                    Type = ScreenshotType.Png,
                });

                var failure = updateBaselines
                    ? WriteBaseline(found, themeLabel, width, actual)
                    : CompareWithBaseline(found, themeLabel, width, actual);
                if (failure is not null)
                {
                    failures.Add(failure);
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static Dictionary<string, string> CookiesFor(string themeLabel) => themeLabel == BlueOrangeThemeLabel
        ? new Dictionary<string, string>
        {
            [StyleGuideSiteFixture.ThemeCookieName] = "dark",
            [StyleGuideSiteFixture.ChangePaletteCookieName] = "blue-orange",
        }
        : new Dictionary<string, string> { [StyleGuideSiteFixture.ThemeCookieName] = themeLabel };

    private static string FileName(StyleGuideCase found, string themeLabel, int width, string suffix = "") =>
        string.Create(CultureInfo.InvariantCulture, $"{found.CaseName}.{themeLabel}.{width}{suffix}.png");

    private static string BaselinePath(StyleGuideCase found, string themeLabel, int width) =>
        Path.Combine(RepositoryFolders.BaselinesFolder, found.PageKebabName, FileName(found, themeLabel, width));

    private static string? WriteBaseline(StyleGuideCase found, string themeLabel, int width, byte[] actual)
    {
        var path = BaselinePath(found, themeLabel, width);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, actual);
        return null;
    }

    private static string? CompareWithBaseline(StyleGuideCase found, string themeLabel, int width, byte[] actual)
    {
        var path = BaselinePath(found, themeLabel, width);
        var name = FileName(found, themeLabel, width);
        if (!File.Exists(path))
        {
            return $"{name}: no baseline. Run infrastructure/update-visual-baselines.sh {found.PageKebabName}";
        }

        var result = ImageComparer.Compare(File.ReadAllBytes(path), actual);
        if (result.Matches)
        {
            return null;
        }

        Directory.CreateDirectory(RepositoryFolders.VisualResultsFolder);
        var actualPath = Path.Combine(RepositoryFolders.VisualResultsFolder, FileName(found, themeLabel, width, ".actual"));
        var differencePath = Path.Combine(RepositoryFolders.VisualResultsFolder, FileName(found, themeLabel, width, ".difference"));
        File.WriteAllBytes(actualPath, actual);
        File.WriteAllBytes(differencePath, result.DifferenceImage);

        return $"{name}: {result.Description} Actual: {actualPath}; difference: {differencePath}.";
    }
}
