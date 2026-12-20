namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary>
/// The five legal documents of decisions section 5 (<c>/legal/{privacy|terms|cookies|affiliate-disclosure|accessibility}/</c>).
/// A slug outside this list is not found before any query runs.
/// </summary>
public static class LegalDocumentSlugs
{
    public const string PathPrefix = "/legal/";

    public static IReadOnlyList<string> All { get; } = ["privacy", "terms", "cookies", "affiliate-disclosure", "accessibility"];

    public static bool Contains(string documentSlug) => All.Contains(documentSlug, StringComparer.Ordinal);

    /// <summary>The canonical path of one document, with leading and trailing slash.</summary>
    public static string UrlPathFor(string documentSlug) => PathPrefix + documentSlug + "/";
}
