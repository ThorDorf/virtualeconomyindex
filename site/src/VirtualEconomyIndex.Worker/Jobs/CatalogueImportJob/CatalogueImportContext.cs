namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>What <see cref="CatalogueImportJob"/> tells each step.</summary>
/// <param name="GameIdentifier">The <c>games</c> row of <c>CatalogueImport:GameSlug</c>.</param>
/// <param name="WasCatalogueEmptyAtStart">True when the game had no <c>items</c> row when the run started.</param>
/// <param name="NowUtc">The time of the call, used for <c>created_at_utc</c> and <c>updated_at_utc</c>.</param>
public sealed record CatalogueImportContext(short GameIdentifier, bool WasCatalogueEmptyAtStart, DateTime NowUtc)
{
    /// <summary>The first batch to write: 0 at the start of a step, otherwise the batch after the last one written.</summary>
    public int FirstBatchIndex { get; init; }

    /// <summary>A step starts no new batch after this time (the call budget, decision TECH-4); it always writes at least one.</summary>
    public DateTime DeadlineUtc { get; init; } = DateTime.MaxValue;
}
