#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Operations;

/// <summary>The pages and links behind one count of the nightly link graph report (owner's weekly dashboard).</summary>
public interface ILinkGraphProblemsQuery
{
    /// <summary>Returns one page of the problems of <paramref name="problemType"/>; never <c>null</c>, an empty list when there are none.</summary>
    Task<LinkGraphProblemsReadModel> GetAsync(LinkGraphProblemType problemType, PagedRequest page, CancellationToken cancellationToken);
}
