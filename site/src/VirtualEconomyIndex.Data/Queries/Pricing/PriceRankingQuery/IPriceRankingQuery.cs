#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The cheapest or most expensive items of a game or of one of its categories, whichever variant that is.</summary>
public interface IPriceRankingQuery
{
    /// <summary>Each item once, with the variant that ranks first. Null when the game or the category is unknown.</summary>
    Task<PriceRankingReadModel?> GetAsync(PriceRankingRequest request, CancellationToken cancellationToken);
}
