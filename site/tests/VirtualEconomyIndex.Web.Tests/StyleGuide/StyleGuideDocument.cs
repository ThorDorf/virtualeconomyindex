using System.Collections.Concurrent;
using AngleSharp;
using AngleSharp.Dom;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

/// <summary>A loaded style guide page of one component, for markup tests (convention C6 of the DES task file).</summary>
public sealed class StyleGuideDocument
{
    private const string CaseAttribute = "data-style-guide-case";
    private const string StageClass = "style-guide-case__stage";

    // Starting the application takes most of a markup test's time and the ordinary style guide always renders the same
    // page, so one application serves every test of the process and each page is requested once. A factory starts its
    // application only when a client is created, so the factory a test passes in costs nothing.
    private static readonly StyleGuideApplicationFactory SharedFactory = new();
    private static readonly ConcurrentDictionary<string, Lazy<Task<string>>> SharedPages = new(StringComparer.Ordinal);

    private StyleGuideDocument(IDocument document)
    {
        Document = document;
    }

    public IDocument Document { get; }

    /// <summary>
    /// Requests <c>/style-guide/{kebabName}/</c>, requires status 200 and parses the HTML. Every call returns its own
    /// document; the HTML of a factory with the default settings comes from the application the tests share.
    /// </summary>
    public static async Task<StyleGuideDocument> LoadAsync(StyleGuideApplicationFactory factory, string kebabName)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentException.ThrowIfNullOrEmpty(kebabName);

        var html = factory.HasDefaultSettings
            ? await SharedPages.GetOrAdd(kebabName, name => new Lazy<Task<string>>(() => RequestPageAsync(SharedFactory, name))).Value
            : await RequestPageAsync(factory, kebabName);

        var context = BrowsingContext.New(Configuration.Default);
        var document = await context.OpenAsync(request => request.Content(html));
        return new StyleGuideDocument(document);
    }

    private static async Task<string> RequestPageAsync(StyleGuideApplicationFactory factory, string kebabName)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri($"/style-guide/{kebabName}/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET /style-guide/{kebabName}/ answered {(int)response.StatusCode}.");
        return html;
    }

    /// <summary>The <c>style-guide-case__stage</c> of the section whose <c>data-style-guide-case</c> is <paramref name="caseName"/>.</summary>
    public IElement Case(string caseName)
    {
        ArgumentException.ThrowIfNullOrEmpty(caseName);

        var sections = Document.QuerySelectorAll($"section[{CaseAttribute}]");
        var section = sections.FirstOrDefault(candidate => string.Equals(candidate.GetAttribute(CaseAttribute), caseName, StringComparison.Ordinal));
        var stage = section?.QuerySelector("." + StageClass);
        if (stage is null)
        {
            var existing = string.Join(", ", sections.Select(candidate => candidate.GetAttribute(CaseAttribute)));
            throw new InvalidOperationException($"No style guide case '{caseName}'. Existing cases: {(existing.Length == 0 ? "none" : existing)}.");
        }

        return stage;
    }
}
