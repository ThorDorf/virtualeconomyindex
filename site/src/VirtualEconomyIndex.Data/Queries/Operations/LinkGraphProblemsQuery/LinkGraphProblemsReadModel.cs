#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Operations;

/// <summary>One page of the problems of one type and the total number of problems of that type.</summary>
public sealed record LinkGraphProblemsReadModel(
    LinkGraphProblemType ProblemType,
    IReadOnlyList<LinkGraphProblemEntryReadModel> Entries,
    int TotalCount);
