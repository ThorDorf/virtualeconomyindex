using AngleSharp;
using AngleSharp.Dom;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

/// <summary>A loaded style guide page of one component, for markup tests (convention C6 of the DES task file).</summary>
public sealed class StyleGuideDocument
{
    private const string CaseAttribute = "data-style-guide-case";
    private const string StageClass = "style-guide-case__stage";

    private StyleGuideDocument(IDocument document)
    {
        Document = document;
    }

    public IDocument Document { get; }

    /// <summary>Requests <c>/style-guide/{kebabName}/</c>, requires status 200 and parses the HTML.</summary>
    public static async Task<StyleGuideDocument> LoadAsync(StyleGuideApplicationFactory factory, string kebabName)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentException.ThrowIfNullOrEmpty(kebabName);

        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri($"/style-guide/{kebabName}/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET /style-guide/{kebabName}/ answered {(int)response.StatusCode}.");

        var context = BrowsingContext.New(Configuration.Default);
        var document = await context.OpenAsync(request => request.Content(html));
        return new StyleGuideDocument(document);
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
