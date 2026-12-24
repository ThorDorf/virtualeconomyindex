using System.Globalization;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>
/// The external identifier of one quality of an item: the item identifier of the game, with <c>-hq</c> behind it for high quality.
/// The two qualities are sold separately, at different prices.
/// </summary>
public readonly record struct UniversalisItemKey(int ItemIdentifier, bool IsHighQuality)
{
    private const string HighQualitySuffix = "-hq";

    public static bool TryParse(string externalIdentifier, out UniversalisItemKey key)
    {
        ArgumentNullException.ThrowIfNull(externalIdentifier);
        bool isHighQuality = externalIdentifier.EndsWith(HighQualitySuffix, StringComparison.Ordinal);
        string number = isHighQuality ? externalIdentifier[..^HighQualitySuffix.Length] : externalIdentifier;
        bool isValid = int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int itemIdentifier);
        key = new UniversalisItemKey(itemIdentifier, isHighQuality);
        return isValid;
    }

    public override string ToString() => ItemIdentifier.ToString(CultureInfo.InvariantCulture) + (IsHighQuality ? HighQualitySuffix : string.Empty);
}
