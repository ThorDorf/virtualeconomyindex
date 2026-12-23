using System.Text.RegularExpressions;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>
/// The rules that connect one content file to others, checked for files with <c>status: published</c> only (except the
/// duplicate slug rule, which covers every file of a folder): related terms and tools name existing files, every short
/// code is a known name of <c>Content:ShortCodes:KnownNames</c>, every internal link is root-relative with a trailing
/// slash, every picture exists, and slugs are unique inside a folder.
/// </summary>
/// <remarks>
/// <c>related-items</c> slugs are database identifiers of the item catalogue, not files, so they are not checked here.
/// </remarks>
internal static partial class ContentReferenceChecker
{
    private const string GlossaryFolderName = "glossary";
    private const string ToolsFolderName = "tools";
    private const char InternalLinkFragmentStart = '#';
    private const char InternalLinkQueryStart = '?';
    private const char RootRelativeSlash = '/';
    private const string PictureFolder = "/images/";
    private const string ProtocolRelativePrefix = "//";

    /// <summary>Every broken reference rule of the documents, as sentences; empty when none is broken.</summary>
    public static IReadOnlyList<string> FindProblems(IReadOnlyList<ContentDocument> documents, IReadOnlySet<string> knownShortCodeNames)
    {
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(knownShortCodeNames);

        var problems = new List<string>(FindDuplicateSlugProblems(documents));
        var glossarySlugs = ContentLibrary.SlugsIn(documents, GlossaryFolderName);
        var toolSlugs = ContentLibrary.SlugsIn(documents, ToolsFolderName);

        foreach (var document in documents)
        {
            if (document.File is not { FrontMatter.Status: ContentStatus.Published } file)
            {
                continue;
            }

            foreach (var term in file.FrontMatter.RelatedTerms.Where(term => !glossarySlugs.Contains(term)))
            {
                problems.Add($"{document.RelativePath}: related-terms names '{term}', which has no file in content/glossary/.");
            }

            foreach (var tool in file.FrontMatter.RelatedTools.Where(tool => !toolSlugs.Contains(tool)))
            {
                problems.Add($"{document.RelativePath}: related-tools names '{tool}', which has no file in content/tools/.");
            }

            foreach (var invocation in ShortCodeScanner.Scan(file.BodyMarkdown).Where(invocation => !knownShortCodeNames.Contains(invocation.Name)))
            {
                problems.Add($"{document.RelativePath}: the short code '{invocation.ToCodeText()}' uses the unknown name '{invocation.Name}'.");
            }

            foreach (Match match in LinkPattern().Matches(file.BodyMarkdown))
            {
                var target = match.Groups["target"].Value;
                if (IsExternalOrFragment(target))
                {
                    continue;
                }

                if (target.StartsWith(PictureFolder, StringComparison.Ordinal))
                {
                    if (!File.Exists(ContentFolderLocator.StaticFilePath(target)))
                    {
                        problems.Add($"{document.RelativePath}: the picture '{target}' does not exist.");
                    }

                    continue;
                }

                if (!IsRootRelativeWithTrailingSlash(target))
                {
                    problems.Add($"{document.RelativePath}: the internal link '{target}' must start with '/' and end with '/'.");
                }
            }
        }

        return problems;
    }

    private static List<string> FindDuplicateSlugProblems(IReadOnlyList<ContentDocument> documents)
    {
        var pathsByFolderAndSlug = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var document in documents)
        {
            if (document.File is not { } file)
            {
                continue;
            }

            var key = document.FolderName + RootRelativeSlash + file.FrontMatter.Slug;
            if (!pathsByFolderAndSlug.TryGetValue(key, out var paths))
            {
                paths = [];
                pathsByFolderAndSlug[key] = paths;
            }

            paths.Add(document.RelativePath);
        }

        return pathsByFolderAndSlug
            .Where(entry => entry.Value.Count > 1)
            .Select(entry => $"The slug '{entry.Key}' is used by {string.Join(", ", entry.Value)}; slugs are unique inside a folder.")
            .ToList();
    }

    /// <summary>A link to a page of another site, a protocol-relative link or an anchor inside the page: not an internal link.</summary>
    private static bool IsExternalOrFragment(string target) =>
        target.Length > 0
        && (target[0] == InternalLinkFragmentStart
            || target.StartsWith(ProtocolRelativePrefix, StringComparison.Ordinal)
            || UriSchemePattern().IsMatch(target));

    private static bool IsRootRelativeWithTrailingSlash(string target)
    {
        var pathEnd = target.IndexOfAny([InternalLinkFragmentStart, InternalLinkQueryStart]);
        var path = pathEnd < 0 ? target : target[..pathEnd];
        return path.Length > 0 && path[0] == RootRelativeSlash && path[^1] == RootRelativeSlash;
    }

    [GeneratedRegex(@"\]\((?<target>[^)\s]*)", RegexOptions.CultureInvariant)]
    private static partial Regex LinkPattern();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9+.\-]*:", RegexOptions.CultureInvariant)]
    private static partial Regex UriSchemePattern();
}
