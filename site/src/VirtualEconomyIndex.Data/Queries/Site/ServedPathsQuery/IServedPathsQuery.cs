#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Site;
#pragma warning restore IDE0130

/// <summary>The paths of every item, case, collection and index page that answers, for leaving out links to pages that do not.</summary>
public interface IServedPathsQuery
{
    /// <summary>One statement, not cached: the caller keeps the result.</summary>
    Task<IReadOnlyList<string>> GetAsync(CancellationToken cancellationToken);
}
