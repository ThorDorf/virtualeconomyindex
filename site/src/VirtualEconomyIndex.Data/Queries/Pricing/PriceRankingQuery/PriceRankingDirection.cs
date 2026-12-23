#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

public enum PriceRankingDirection
{
    /// <summary>The lowest reference price first.</summary>
    Cheapest,

    /// <summary>The highest reference price first.</summary>
    MostExpensive,
}
