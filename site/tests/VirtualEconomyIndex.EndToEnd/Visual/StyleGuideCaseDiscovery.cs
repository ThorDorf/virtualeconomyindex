using Microsoft.Playwright;

namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>
/// Opens <c>/style-guide/</c>, follows every link to a page below it, and returns each page that answers 200 and every
/// element with <c>data-style-guide-case</c> on those pages. A linked page that answers 404 (a foundation page whose task
/// has not run yet) is left out; any other status fails the discovery.
/// </summary>
public static class StyleGuideCaseDiscovery
{
    public const string IndexPath = "/style-guide/";

    private const string LinkScript = """
        anchors => anchors.map(anchor => new URL(anchor.getAttribute('href'), document.baseURI))
            .filter(address => address.origin === location.origin)
            .map(address => address.pathname)
        """;

    private const string CaseScript = """
        elements => elements.map(element => ({
            name: element.getAttribute('data-style-guide-case'),
            usesChangePalette: element.matches('[data-style-guide-palette="change"]')
                || element.querySelector('[data-style-guide-palette="change"]') !== null
        }))
        """;

    public static async Task<StyleGuideCatalogue> DiscoverAsync(IBrowserContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var page = await context.NewPageAsync();
        await OpenAsync(page, IndexPath);
        var linkedPaths = await page.Locator("a[href]").EvaluateAllAsync<string[]>(LinkScript);

        var pages = new List<StyleGuidePage> { new(string.Empty, IndexPath) };
        var cases = new List<StyleGuideCase>();
        foreach (var path in linkedPaths
            .Where(path => path.StartsWith(IndexPath, StringComparison.Ordinal) && path.Length > IndexPath.Length)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal))
        {
            if (!await OpenAsync(page, path))
            {
                continue;
            }

            var kebabName = path[IndexPath.Length..].Trim('/');
            pages.Add(new StyleGuidePage(kebabName, path));
            var found = await page.Locator("[data-style-guide-case]").EvaluateAllAsync<DiscoveredCase[]>(CaseScript);
            cases.AddRange(found.Select(discovered => new StyleGuideCase(kebabName, discovered.Name, discovered.UsesChangePalette)));
        }

        var duplicates = cases.GroupBy(found => (found.PageKebabName, found.CaseName)).Where(group => group.Count() > 1).Select(group => group.Key.CaseName).ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException($"Style guide case names must be unique on a page: {string.Join(", ", duplicates)}.");
        }

        return new StyleGuideCatalogue(pages, cases);
    }

    /// <summary>Opens the path; false when it answers 404, an exception for any other status than 200.</summary>
    private static async Task<bool> OpenAsync(IPage page, string path)
    {
        var response = await page.GotoAsync(path) ?? throw new InvalidOperationException($"No response for {path}.");
        if (response.Status == 404 && path != IndexPath)
        {
            return false;
        }

        if (response.Status != 200)
        {
            throw new InvalidOperationException($"{path} answered {response.Status}; the style guide must be switched on (StyleGuide:Enabled).");
        }

        return true;
    }

    private sealed class DiscoveredCase
    {
        public string Name { get; set; } = string.Empty;

        public bool UsesChangePalette { get; set; }
    }
}
