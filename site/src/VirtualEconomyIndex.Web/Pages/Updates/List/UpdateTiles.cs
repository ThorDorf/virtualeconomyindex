using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

namespace VirtualEconomyIndex.Web.Pages.Updates.List;

/// <summary>The published update pages of a game, newest first, and their tiles.</summary>
public sealed class UpdateTiles(
    IContentDocumentService contentDocumentService,
    IEditorialShowcaseBuilder showcaseBuilder)
{
    /// <summary>The upper bound of pages read, so a faulty list query can never loop forever.</summary>
    private const int MaximumPageCount = 100;

    public async Task<IReadOnlyList<ContentSummary>> ReadAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var updates = new List<ContentSummary>();
        for (var pageNumber = 1; pageNumber <= MaximumPageCount; pageNumber++)
        {
            var page = await contentDocumentService.ListAsync(ContentType.Update, pageNumber, cancellationToken);
            if (page.Count == 0)
            {
                break;
            }

            updates.AddRange(page.Where(update => string.Equals(update.GameSlug, gameSlug, StringComparison.Ordinal)));
        }

        // The address ends with the date of the update, which settles texts published on the same day.
        return [.. updates.OrderByDescending(update => update.PublishedOn).ThenByDescending(update => update.UrlPath, StringComparer.Ordinal)];
    }

    public Task<IReadOnlyList<EditorialTile>> BuildAsync(IReadOnlyCollection<ContentSummary> updates, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(updates);
        return showcaseBuilder.BuildTilesAsync(updates.Select(update => update.UrlPath), cancellationToken);
    }
}
