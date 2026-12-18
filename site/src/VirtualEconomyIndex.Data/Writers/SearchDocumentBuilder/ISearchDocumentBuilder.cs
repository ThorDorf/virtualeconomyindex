using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>Builds the rows of <c>search_documents</c> from the catalogue, marketplaces, indexes and content pages.</summary>
public interface ISearchDocumentBuilder
{
    /// <summary>
    /// Upserts the documents of one type and deletes the documents of that type whose entity no longer qualifies,
    /// with two SQL statements. Running it again with unchanged sources changes nothing and returns 0.
    /// </summary>
    /// <returns>
    /// The number of rows the database reports as affected: an inserted or deleted row counts 1 and a changed row
    /// counts 2 (the MySQL rule for <c>ON DUPLICATE KEY UPDATE</c>); 0 when nothing changed.
    /// </returns>
    Task<int> RebuildAsync(SearchDocumentType documentType, CancellationToken cancellationToken);
}
