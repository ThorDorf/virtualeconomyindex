using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>
/// The per-file rules of <c>content/README.md</c> sections 1 and 2 that are not in the validator: the file parses, its path
/// is <c>content/&lt;folder&gt;/&lt;slug&gt;.md</c> with a known folder, its type belongs to that folder, and its author and
/// reviewer name files in <c>content/authors/</c>. The rules of the validator are run as well.
/// </summary>
internal static class ContentFileChecker
{
    private const string MarkdownExtension = ".md";
    private const char PathSeparator = '/';

    /// <summary>Every broken rule of one file, as a sentence; empty when the file is correct.</summary>
    public static IReadOnlyList<string> FindProblems(
        ContentDocument document,
        ContentFrontMatterValidator validator,
        IReadOnlySet<string> authorSlugs)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(authorSlugs);

        if (document.File is null)
        {
            return [$"{document.RelativePath}: the file does not parse. {document.ParseError}"];
        }

        var problems = new List<string>();
        var frontMatter = document.File.FrontMatter;

        if (document.RelativePath.Count(character => character == PathSeparator) != 1)
        {
            problems.Add($"{document.RelativePath}: the file must lie directly in one folder: content/<folder>/<slug>.md.");
        }
        else if (!ContentFolderTypes.IsKnownFolder(document.FolderName))
        {
            problems.Add($"{document.RelativePath}: the folder '{document.FolderName}' is not one of the folders of content/README.md section 1.");
        }
        else if (!ContentFolderTypes.TypeMatchesFolder(document.FolderName, frontMatter.Type))
        {
            problems.Add($"{document.RelativePath}: a file of type '{frontMatter.Type.ToString().ToLowerInvariant()}' does not belong in the folder '{document.FolderName}'.");
        }

        if (document.FileName != frontMatter.Slug + MarkdownExtension)
        {
            problems.Add($"{document.RelativePath}: the file name must be the slug '{frontMatter.Slug}' with the ending {MarkdownExtension}.");
        }

        problems.AddRange(validator.Validate(document.File).Select(error => $"{document.RelativePath}: {error.Key}: {error.Message}"));

        if (!string.IsNullOrWhiteSpace(frontMatter.Author) && !authorSlugs.Contains(frontMatter.Author))
        {
            problems.Add($"{document.RelativePath}: author '{frontMatter.Author}' has no file in content/authors/.");
        }

        if (!string.IsNullOrWhiteSpace(frontMatter.Reviewer) && !authorSlugs.Contains(frontMatter.Reviewer))
        {
            problems.Add($"{document.RelativePath}: reviewer '{frontMatter.Reviewer}' has no file in content/authors/.");
        }

        return problems;
    }
}
