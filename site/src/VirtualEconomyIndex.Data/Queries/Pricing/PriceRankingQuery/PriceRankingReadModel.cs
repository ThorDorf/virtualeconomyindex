#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="CategoryName">The name of the category, or null for the whole game.</param>
/// <param name="Rows">The items in order; empty while none has enough prices.</param>
public sealed record PriceRankingReadModel(string? CategoryName, IReadOnlyList<PriceRankingRowReadModel> Rows);
