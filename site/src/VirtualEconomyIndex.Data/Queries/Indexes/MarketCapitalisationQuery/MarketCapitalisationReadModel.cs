using VirtualEconomyIndex.Domain.Indexes;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Indexes;
#pragma warning restore IDE0130

/// <summary>The capitalisation snapshots of one scope, ascending by time.</summary>
public sealed record MarketCapitalisationReadModel(
    CapitalisationScopeType ScopeType,
    int ScopeIdentifier,
    IReadOnlyList<MarketCapitalisationPointReadModel> Snapshots);
