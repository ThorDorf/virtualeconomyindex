#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The items of a game that High Level Alchemy turns into more coins than they cost.</summary>
public interface IHighAlchemyQuery
{
    /// <summary>The items with the price of the rune each cast uses up; null when the game or that rune has no price.</summary>
    Task<HighAlchemyReadModel?> GetAsync(HighAlchemyRequest request, CancellationToken cancellationToken);
}
