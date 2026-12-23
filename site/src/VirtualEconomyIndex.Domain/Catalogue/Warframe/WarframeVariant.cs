#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>item_variants.attributes</c> of a Warframe item that has ranks or is a set.</summary>
/// <param name="Rank">The rank of a mod or an arcane.</param>
/// <param name="Parts">What a set consists of.</param>
public sealed record WarframeVariant(int? Rank = null, IReadOnlyList<WarframeSetPart>? Parts = null) : IVariantAttributes
{
    public IReadOnlyList<VariantDimensionValue> GetDimensions() =>
        Rank is { } rank ? [new VariantDimensionValue("rank", GetLabel(rank), GetLabel(rank), rank)] : [];

    /// <summary>How the players call a rank: "Unranked", "Rank 5".</summary>
    public static string GetLabel(int rank) => rank == 0 ? "Unranked" : FormattableString.Invariant($"Rank {rank}");
}

/// <summary>One part of a set.</summary>
/// <param name="SourceKey"><c>items.source_key</c> of the part.</param>
/// <param name="Quantity">How many of it the set needs.</param>
public sealed record WarframeSetPart(string SourceKey, int Quantity);
