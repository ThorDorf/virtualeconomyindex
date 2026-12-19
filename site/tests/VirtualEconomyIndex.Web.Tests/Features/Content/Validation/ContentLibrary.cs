using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>
/// Loads the Markdown files of a content folder as <see cref="ContentDocument"/>s. Files whose path has a folder or a
/// file name that starts with an underscore, and every <c>README.md</c>, are not content and are left out
/// (<c>content/README.md</c> section 1, working-material rule).
/// </summary>
internal static class ContentLibrary
{
    private const string MarkdownExtension = ".md";
    private const string ReadmeFileName = "README.md";
    private const char UnderscorePrefix = '_';

    private static readonly Lazy<IReadOnlyList<ContentDocument>> RepositoryDocuments =
        new(() => Load(ContentFolderLocator.ContentDirectory));

    /// <summary>Every content file of the repository's <c>content/</c> folder.</summary>
    public static IReadOnlyList<ContentDocument> Repository => RepositoryDocuments.Value;

    /// <summary>Loads the content files below <paramref name="contentDirectory"/>; a missing or empty folder gives an empty list.</summary>
    public static IReadOnlyList<ContentDocument> Load(string contentDirectory)
    {
        ArgumentNullException.ThrowIfNull(contentDirectory);

        if (!Directory.Exists(contentDirectory))
        {
            return [];
        }

        var parser = new ContentFileParser();
        var documents = new List<ContentDocument>();
        foreach (var fullPath in Directory.EnumerateFiles(contentDirectory, "*", SearchOption.AllDirectories))
        {
            if (!fullPath.EndsWith(MarkdownExtension, StringComparison.Ordinal))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(contentDirectory, fullPath).Replace('\\', '/');
            var segments = relativePath.Split('/');
            if (segments[^1] == ReadmeFileName || segments.Any(segment => segment.StartsWith(UnderscorePrefix)))
            {
                continue;
            }

            var text = File.ReadAllText(fullPath);
            ContentFile? file = null;
            string? parseError = null;
            try
            {
                file = parser.Parse(text);
            }
            catch (ContentFormatException exception)
            {
                parseError = exception.Message;
            }

            var folderName = segments.Length == 2 ? segments[0] : string.Empty;
            documents.Add(new ContentDocument(relativePath, folderName, segments[^1], text, file, parseError));
        }

        return documents.OrderBy(document => document.RelativePath, StringComparer.Ordinal).ToList();
    }

    /// <summary>The slugs of the files directly inside <paramref name="folderName"/>.</summary>
    public static IReadOnlySet<string> SlugsIn(IReadOnlyList<ContentDocument> documents, string folderName) =>
        documents.Where(document => document.FolderName == folderName).Select(document => document.Slug).ToHashSet(StringComparer.Ordinal);
}
