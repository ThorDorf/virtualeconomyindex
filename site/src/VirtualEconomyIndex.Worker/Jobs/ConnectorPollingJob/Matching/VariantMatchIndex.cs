namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

/// <summary>
/// Immutable lookup from market hash name (and, as a fallback, the marketplace's own identifier) to a variant identifier.
/// Names are compared ordinally exactly as received: no trimming and no case folding. Nothing is ever created.
/// </summary>
public sealed class VariantMatchIndex
{
    private readonly Dictionary<string, int> variantsByMarketHashName;
    private readonly Dictionary<string, int> variantsByExternalIdentifier;

    public VariantMatchIndex(
        IEnumerable<KeyValuePair<string, int>> variantsByMarketHashName,
        IEnumerable<KeyValuePair<string, int>> variantsByExternalIdentifier)
    {
        ArgumentNullException.ThrowIfNull(variantsByMarketHashName);
        ArgumentNullException.ThrowIfNull(variantsByExternalIdentifier);

        this.variantsByMarketHashName = new Dictionary<string, int>(variantsByMarketHashName, StringComparer.Ordinal);
        this.variantsByExternalIdentifier = new Dictionary<string, int>(variantsByExternalIdentifier, StringComparer.Ordinal);
    }

    /// <summary>The number of variants that can be matched by market hash name.</summary>
    public int MarketHashNameCount => variantsByMarketHashName.Count;

    /// <summary>The number of marketplace mappings.</summary>
    public int ExternalIdentifierCount => variantsByExternalIdentifier.Count;

    public bool TryMatch(string marketHashName, string? externalItemIdentifier, out int variantIdentifier)
    {
        ArgumentNullException.ThrowIfNull(marketHashName);

        if (variantsByMarketHashName.TryGetValue(marketHashName, out variantIdentifier))
        {
            return true;
        }

        if (externalItemIdentifier is not null && variantsByExternalIdentifier.TryGetValue(externalItemIdentifier, out variantIdentifier))
        {
            return true;
        }

        variantIdentifier = 0;
        return false;
    }
}
