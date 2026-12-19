#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>The ranked results of one search. <see cref="Text"/> is the trimmed query text.</summary>
public sealed record SearchReadModel(string Text, IReadOnlyList<SearchResultReadModel> Results);
