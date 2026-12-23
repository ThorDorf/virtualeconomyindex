#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>One index with its constituents, statistics and methodology link (product specification section 3.14).</summary>
public interface IIndexPageQuery
{
    /// <summary>The page of the index with this slug; <c>null</c> unless the index exists and its status is <c>Live</c>.</summary>
    Task<IndexPageReadModel?> GetAsync(string indexSlug, CancellationToken cancellationToken);

    /// <summary>As <see cref="GetAsync"/>, and also an index with status <c>Draft</c>: its own page says what it measures before it has started.</summary>
    Task<IndexPageReadModel?> GetIncludingDraftAsync(string indexSlug, CancellationToken cancellationToken) => GetAsync(indexSlug, cancellationToken);
}
