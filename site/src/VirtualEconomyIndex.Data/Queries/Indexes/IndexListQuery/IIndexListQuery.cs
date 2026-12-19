#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>Reads every live index with its value, changes and sparkline (data model section 7, row <c>IndexList</c>).</summary>
public interface IIndexListQuery
{
    /// <summary>Returns the live indexes ordered by identifier. The result is never <c>null</c>; it is empty when no index is live.</summary>
    Task<IndexListReadModel> GetAsync(CancellationToken cancellationToken);
}
