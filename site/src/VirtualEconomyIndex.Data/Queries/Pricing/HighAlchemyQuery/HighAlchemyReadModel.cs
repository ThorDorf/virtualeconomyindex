#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="RunePrice">The price of the rune one cast uses up, in coins.</param>
/// <param name="CalculatedAtUtc">When the newest of the prices was calculated.</param>
/// <param name="Items">The items that give a profit after the rune, the highest profit per cast first.</param>
public sealed record HighAlchemyReadModel(decimal RunePrice, DateTime CalculatedAtUtc, IReadOnlyList<HighAlchemyItemReadModel> Items)
{
    /// <summary>The picture of the rune as the catalogue stores it, or null.</summary>
    public string? RuneImageSourceUrl { get; init; }
}
