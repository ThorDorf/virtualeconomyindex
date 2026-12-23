using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

/// <summary>Finds what an editorial page can show of itself: its items, and the line of an item or of its own chart.</summary>
public interface IEditorialShowcaseBuilder
{
    /// <summary>
    /// The first item of the front matter's <c>related-items</c> that the catalogue has, else our own drawing for the text
    /// with the line of the first chart in the text.
    /// </summary>
    Task<EditorialShowcase> BuildAsync(ContentDocument document, CancellationToken cancellationToken);

    /// <summary>Only the picture of <see cref="BuildAsync"/>, without prices, for a list of many texts.</summary>
    Task<EditorialPicture> BuildPictureAsync(ContentDocument document, CancellationToken cancellationToken);

    /// <summary>The items of <c>related-items</c> whose page is served, as cards.</summary>
    Task<IReadOnlyList<ItemGridEntry>> BuildItemsAsync(ContentDocument document, CancellationToken cancellationToken);

    /// <summary>A tile for each path that has a published document, in the order given.</summary>
    Task<IReadOnlyList<EditorialTile>> BuildTilesAsync(IEnumerable<string> urlPaths, CancellationToken cancellationToken);
}
