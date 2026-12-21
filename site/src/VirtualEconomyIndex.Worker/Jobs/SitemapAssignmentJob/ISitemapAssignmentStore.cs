using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

/// <summary>The reads and writes of <see cref="SitemapAssignmentJob"/>.</summary>
public interface ISitemapAssignmentStore
{
    /// <summary>
    /// <c>Indexable</c> pages with a null <c>sitemap_file_name</c> and an identifier above <paramref name="afterIdentifier"/>, in order of
    /// identifier, with what the name needs: the game's slug, the cohort's number and the content type of a content page.
    /// </summary>
    Task<IReadOnlyList<UnassignedPage>> ReadUnassignedPagesAsync(int afterIdentifier, int limit, CancellationToken cancellationToken);

    /// <summary>The highest existing part of <paramref name="baseName"/> and how many pages it holds.</summary>
    Task<SitemapFileFill> ReadFileFillAsync(string baseName, CancellationToken cancellationToken);

    /// <summary>Writes the names. A page that has a name already is left alone. Returns the number of pages that received a name.</summary>
    Task<int> AssignAsync(IReadOnlyList<SitemapAssignment> assignments, CancellationToken cancellationToken);

    /// <summary>
    /// Looks at the next <paramref name="limit"/> <c>Item</c>, <c>Variant</c> and <c>Container</c> pages after
    /// <paramref name="afterIdentifier"/> and sets <c>content_changed_at_utc</c> to <paramref name="todayStartUtc"/> on those whose stored value
    /// is older and whose daily close or marketplace count on <paramref name="yesterday"/> differs from <paramref name="dayBefore"/>.
    /// </summary>
    Task<PriceChangeBatch> MarkPriceChangesAsync(
        int afterIdentifier,
        int limit,
        DateOnly yesterday,
        DateOnly dayBefore,
        DateTime todayStartUtc,
        CancellationToken cancellationToken);
}

/// <summary>A page that needs a file name.</summary>
/// <param name="Identifier">The <c>page_index_states</c> row.</param>
/// <param name="PageType">The page type.</param>
/// <param name="GameSlug">The slug of the page's game; null when the page has no game.</param>
/// <param name="CohortNumber">The number of the page's cohort; null for an ungated page.</param>
/// <param name="ContentType">The type of the content page behind a <c>Content</c> page; null otherwise.</param>
public sealed record UnassignedPage(int Identifier, PageType PageType, string? GameSlug, short? CohortNumber, string? ContentType);

/// <summary>One name to store.</summary>
public sealed record SitemapAssignment(int Identifier, string FileName);

/// <summary>The result of one batch of the lastmod part.</summary>
/// <param name="ChangedCount">Pages whose <c>content_changed_at_utc</c> moved.</param>
/// <param name="LastIdentifier">The last page the batch looked at; null when there was no page left to look at.</param>
public sealed record PriceChangeBatch(int ChangedCount, int? LastIdentifier);
