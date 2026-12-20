namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2100;

/// <summary>Reads what <see cref="VeiCs2100SelectionRule"/> needs (rule 4 of the workstream: raw SQL through the data source).</summary>
public interface IVeiCs2100Store
{
    /// <summary>True when the index has at least one row in <c>index_constituents</c>, current or ended.</summary>
    Task<bool> HasConstituentsAsync(short indexIdentifier, CancellationToken cancellationToken);

    /// <summary>
    /// The variants of the items of the game's classes <paramref name="itemClassKeys"/> that have a reference price row, and their
    /// <c>reference_price_daily</c> rows from <paramref name="firstDate"/> to <paramref name="lastDate"/> inclusive.
    /// </summary>
    Task<(IReadOnlyList<VeiCs2100Variant> Variants, IReadOnlyList<VeiCs2100Day> Days)> ReadAsync(
        string gameSlug,
        IReadOnlyList<string> itemClassKeys,
        DateOnly firstDate,
        DateOnly lastDate,
        CancellationToken cancellationToken);
}
