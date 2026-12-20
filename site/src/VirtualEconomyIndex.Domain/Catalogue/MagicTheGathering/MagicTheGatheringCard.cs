#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The <c>items.attributes</c> of a Magic: The Gathering card.</summary>
/// <param name="OracleIdentifier">The oracle identifier shared by every printing.</param>
/// <param name="TypeLine">The type line.</param>
/// <param name="ManaCost">The mana cost, for example <c>{1}{G}</c>, or null.</param>
/// <param name="Colours">The colour letters (<c>W</c>, <c>U</c>, <c>B</c>, <c>R</c>, <c>G</c>); empty for a colourless card.</param>
public sealed record MagicTheGatheringCard(string OracleIdentifier, string TypeLine, string? ManaCost, IReadOnlyList<string> Colours) : IItemAttributes
{
    /// <summary>By value, which a record does not do for its list: the colours are compared in order.</summary>
    public bool Equals(MagicTheGatheringCard? other) =>
        other is not null
        && string.Equals(OracleIdentifier, other.OracleIdentifier, StringComparison.Ordinal)
        && string.Equals(TypeLine, other.TypeLine, StringComparison.Ordinal)
        && string.Equals(ManaCost, other.ManaCost, StringComparison.Ordinal)
        && Colours.SequenceEqual(other.Colours, StringComparer.Ordinal);

    public override int GetHashCode() => HashCode.Combine(OracleIdentifier, TypeLine, ManaCost, Colours.Count);
}
