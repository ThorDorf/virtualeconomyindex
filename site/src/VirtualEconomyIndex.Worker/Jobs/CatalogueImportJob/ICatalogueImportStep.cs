using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// One part of <see cref="CatalogueImportJob"/>. The job runs every registered step in <see cref="Order"/> (rarities 100,
/// categories 200, items 300, variants 400; ING-021 adds its steps after them). A step never deletes a row and never
/// changes a slug (decision URL-5). A step that has more work than one call can do writes in batches, each in its own
/// transaction, starts at <see cref="CatalogueImportContext.FirstBatchIndex"/>, stops before
/// <see cref="CatalogueImportContext.DeadlineUtc"/> and returns <see cref="CatalogueImportCounts.NextBatchIndex"/>.
/// Register a step with <c>AddCatalogueImportStep&lt;TStep&gt;()</c>.
/// </summary>
public interface ICatalogueImportStep
{
    /// <summary>The position of the step in the import; lower runs first.</summary>
    int Order { get; }

    /// <summary>Writes the step's table from the snapshot and returns what it added, changed and left unchanged.</summary>
    Task<CatalogueImportCounts> ExecuteAsync(
        CounterStrike2CatalogueSnapshot snapshot,
        CatalogueImportContext context,
        CancellationToken cancellationToken);
}
