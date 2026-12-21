using System.Globalization;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

/// <summary>
/// The file names of search playbook section 4.6, as pure functions: <c>{section}-cohort-{nn}-{part}</c> for gated pages and
/// <c>{section}-{part}</c> for ungated pages. The stored value has no path and no <c>.xml</c>.
/// </summary>
public static partial class SitemapFileNamer
{
    /// <summary>The longest <c>page_index_states.sitemap_file_name</c> (data model section 2.4).</summary>
    public const int MaximumFileNameLength = 120;

    /// <summary>
    /// The name without its part, for example <c>cs2-items-cohort-01</c> or <c>learn</c>. Null when the section needs the game's slug and the
    /// page has none, because such a page cannot get its permanent name.
    /// </summary>
    /// <param name="pageType">The page's type.</param>
    /// <param name="gameSlug">The slug of the page's game; null when the page has no game.</param>
    /// <param name="contentType">The <c>content_pages.content_type</c> of a <c>Content</c> page; null when unknown.</param>
    /// <param name="cohortNumber">The <c>cohort_number</c> of a gated page; null for an ungated page.</param>
    /// <param name="options">The section names.</param>
    public static string? BaseName(PageType pageType, string? gameSlug, string? contentType, short? cohortNumber, SitemapAssignmentJobOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var section = SectionOf(pageType, contentType, options);
        if (section.Contains(SitemapAssignmentJobOptions.GamePlaceholder, StringComparison.Ordinal))
        {
            if (string.IsNullOrEmpty(gameSlug))
            {
                return null;
            }

            section = section.Replace(SitemapAssignmentJobOptions.GamePlaceholder, gameSlug, StringComparison.Ordinal);
        }

        return cohortNumber is { } number
            ? string.Create(CultureInfo.InvariantCulture, $"{section}-cohort-{number:00}")
            : section;
    }

    /// <summary>The complete name of a part, for example <c>cs2-items-cohort-01-2</c>.</summary>
    public static string FileName(string baseName, int part)
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"{baseName}-{part}");
        return name.Length <= MaximumFileNameLength
            ? name
            : throw new InvalidOperationException($"The sitemap file name {name} is longer than {MaximumFileNameLength} characters.");
    }

    /// <summary>
    /// Finds the highest existing part of <paramref name="baseName"/> among the stored names and how many pages it holds. A name that
    /// belongs to another base name (<c>cs2-items-cohort-01-1</c> is not a part of <c>cs2-items</c>) is ignored.
    /// </summary>
    /// <param name="baseName">The name without its part.</param>
    /// <param name="storedNames">Distinct stored names with the number of pages that carry each.</param>
    public static SitemapFileFill FindFill(string baseName, IEnumerable<KeyValuePair<string, int>> storedNames)
    {
        ArgumentNullException.ThrowIfNull(storedNames);

        var pattern = new Regex("^" + Regex.Escape(baseName) + "-(?<part>[0-9]{1,9})$", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1));
        var fill = new SitemapFileFill(0, 0);
        foreach (var (name, count) in storedNames)
        {
            var match = pattern.Match(name);
            if (match.Success && int.Parse(match.Groups["part"].Value, CultureInfo.InvariantCulture) is var part && part > fill.HighestPart)
            {
                fill = new SitemapFileFill(part, count);
            }
        }

        return fill;
    }

    private static string SectionOf(PageType pageType, string? contentType, SitemapAssignmentJobOptions options)
    {
        if (pageType == PageType.Content)
        {
            return contentType is not null && options.ContentSections.TryGetValue(contentType, out var contentSection)
                ? contentSection
                : options.DefaultContentSection;
        }

        return options.Sections[pageType.ToString()];
    }
}

/// <summary>The highest existing part of a base name and the number of pages in it; part 0 means no file exists yet.</summary>
public readonly record struct SitemapFileFill(int HighestPart, int PagesInHighestPart);
