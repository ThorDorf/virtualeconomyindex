namespace VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;

/// <summary>The reads and writes of <see cref="IndexBackcastJob"/>.</summary>
public interface IIndexBackcastStore
{
    /// <summary>Every <c>Live</c> index with an identifier of at least <paramref name="fromIdentifier"/>, in identifier order.</summary>
    Task<IReadOnlyList<BackcastIndex>> ReadIndexesAsync(short fromIdentifier, CancellationToken cancellationToken);

    /// <summary>The constituents of the index's first constitution; empty for an index without constituents.</summary>
    Task<IReadOnlyList<FirstConstituent>> ReadFirstConstituentsAsync(short indexIdentifier, CancellationToken cancellationToken);

    /// <summary>
    /// The closes of the variants, of either history basis, from <paramref name="fromDay"/> to <paramref name="toDay"/>, and each
    /// variant's newest close before <paramref name="fromDay"/>.
    /// </summary>
    Task<IReadOnlyList<VariantClose>> ReadClosesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateOnly fromDay,
        DateOnly toDay,
        CancellationToken cancellationToken);

    /// <summary>Inserts final <c>Daily</c> values. A stored value is replaced only when its day is before <paramref name="constitutionDay"/>.</summary>
    Task InsertAsync(short indexIdentifier, IReadOnlyList<BackcastIndexValue> values, DateOnly constitutionDay, CancellationToken cancellationToken);
}
