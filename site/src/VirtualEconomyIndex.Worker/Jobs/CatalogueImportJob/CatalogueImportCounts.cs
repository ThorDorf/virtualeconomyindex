namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>What one step of <see cref="CatalogueImportJob"/> did to its table.</summary>
/// <param name="TableName">The table the counts are about, for example <c>items</c>.</param>
/// <param name="Added">Rows inserted.</param>
/// <param name="Changed">Existing rows of which at least one column was updated.</param>
/// <param name="Unchanged">Existing rows that already held the snapshot's values.</param>
public sealed record CatalogueImportCounts(string TableName, int Added, int Changed, int Unchanged)
{
    /// <summary>
    /// Null when the step finished. Otherwise the step stopped at its deadline and the job calls it again, at a later
    /// <c>/jobs/run</c> call, with <see cref="CatalogueImportContext.FirstBatchIndex"/> set to this value.
    /// </summary>
    public int? NextBatchIndex { get; init; }
}
