namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

public static class MoversStoreExtensions
{
    /// <summary>
    /// The variants of a game that pass its filters, with everything <see cref="MoverCandidate.ChangeFor"/> needs to tell a real move from
    /// an odd price. <paramref name="only"/> limits them to some variants, or is null for all.
    /// </summary>
    public static async Task<IReadOnlyList<MoverCandidate>> ReadCheckedCandidatesAsync(
        this IMoversStore store,
        short gameIdentifier,
        MoversRules rules,
        DateTime nowUtc,
        IReadOnlySet<int>? only,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(rules);
        var candidates = await store.ReadCandidatesAsync(gameIdentifier, rules, cancellationToken).ConfigureAwait(false);
        if (only is not null)
        {
            candidates = [.. candidates.Where(candidate => only.Contains(candidate.VariantIdentifier))];
        }

        if (rules.SteadyPrices is { } steadyPrices && candidates.Count > 0)
        {
            var ranges = (await store.ReadPriceRangesAsync([.. candidates.Select(candidate => candidate.VariantIdentifier)], steadyPrices, nowUtc, cancellationToken).ConfigureAwait(false))
                .ToDictionary(range => range.VariantIdentifier);
            candidates = [.. candidates.Where(candidate => ranges.ContainsKey(candidate.VariantIdentifier)).Select(candidate => candidate with { Ranges = ranges[candidate.VariantIdentifier] })];
        }

        return [.. candidates.Select(candidate => candidate with { Rules = rules })];
    }
}
