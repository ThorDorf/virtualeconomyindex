#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Operations;
#pragma warning restore IDE0130

/// <summary>The owner's weekly indexation view: cohorts with their newest check, the newest link report and crawler activity (data model section 7).</summary>
public interface IIndexationDashboardQuery
{
    /// <summary>Returns the dashboard; never <c>null</c>. Empty lists and <c>null</c> members stand for missing rows.</summary>
    Task<IndexationDashboardReadModel> GetAsync(CancellationToken cancellationToken);
}
