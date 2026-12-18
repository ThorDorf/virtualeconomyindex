using System.Globalization;
using System.Text;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

/// <summary>
/// Chooses a phrasing by the 64-bit FNV-1a hash of <c>"{familyKey}:{pageIdentifier}"</c>, so a page keeps its wording
/// on every render, in every process, while neighbouring pages differ (rule S12: no <c>string.GetHashCode</c>, no
/// random choice, no clock).
/// </summary>
public static class StablePhrasingSelector
{
    private const ulong FowlerNollVoOffsetBasis = 14695981039346656037UL;
    private const ulong FowlerNollVoPrime = 1099511628211UL;

    /// <summary>The index of the phrasing, from 0 to <paramref name="phrasingCount"/> minus 1.</summary>
    public static int Select(string familyKey, long pageIdentifier, int phrasingCount)
    {
        ArgumentNullException.ThrowIfNull(familyKey);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(phrasingCount);

        var text = string.Create(CultureInfo.InvariantCulture, $"{familyKey}:{pageIdentifier}");
        return (int)(Hash(Encoding.UTF8.GetBytes(text)) % (ulong)phrasingCount);
    }

    /// <summary>The 64-bit FNV-1a hash of <paramref name="bytes"/>.</summary>
    public static ulong Hash(ReadOnlySpan<byte> bytes)
    {
        var hash = FowlerNollVoOffsetBasis;
        foreach (var value in bytes)
        {
            hash ^= value;
            hash = unchecked(hash * FowlerNollVoPrime);
        }

        return hash;
    }
}
