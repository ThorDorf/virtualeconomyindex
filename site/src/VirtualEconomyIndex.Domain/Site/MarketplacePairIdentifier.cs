namespace VirtualEconomyIndex.Domain.Site;

/// <summary>
/// The one number that stands for two marketplaces in <c>page_index_states.entity_identifier</c> of a
/// <see cref="PageType.MarketplaceComparison"/> page: the first marketplace times <see cref="Factor"/> plus the second. The first
/// is the one whose slug comes first in the alphabet, as in the address of the page.
/// </summary>
public static class MarketplacePairIdentifier
{
    /// <summary>One more than the largest marketplace identifier (<c>SMALLINT</c>), so no two pairs share a number.</summary>
    public const int Factor = short.MaxValue + 1;

    public static int Combine(short first, short second)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(first);
        ArgumentOutOfRangeException.ThrowIfNegative(second);
        return (first * Factor) + second;
    }

    public static (short First, short Second) Split(int pairIdentifier)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pairIdentifier);
        return ((short)(pairIdentifier / Factor), (short)(pairIdentifier % Factor));
    }
}
