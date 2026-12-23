using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary>The reads of <see cref="SourceHistoryImportJob"/> and its progress row; history rows go through the source history writer.</summary>
public interface ISourceHistoryImportStore
{
    /// <summary>The game, or null when it does not exist or has no source game key.</summary>
    Task<ImportGame?> ReadGameAsync(string gameSlug, CancellationToken cancellationToken);

    /// <summary>Every variant of the game that has a market hash name.</summary>
    Task<IReadOnlyList<ImportVariant>> ReadVariantsAsync(short gameIdentifier, CancellationToken cancellationToken);

    /// <summary>The default variants of the game with the most money listed (<paramref name="mostListedCount"/>), then those with the most sales in the last 30 days, by any source's window statistics; the others without a sale are left out.</summary>
    Task<IReadOnlyList<ImportVariant>> ReadVariantsOfOtherGameAsync(short gameIdentifier, int mostListedCount, int maximumCount, CancellationToken cancellationToken);

    /// <summary>
    /// The item, variant and container pages of the open cohorts, and those that would fill the next planned cohort: the unreleased
    /// pages with the highest release priority, as many as its size limit (data model section 2.4).
    /// </summary>
    Task<CohortPages> ReadCohortPagesAsync(short gameIdentifier, CancellationToken cancellationToken);

    /// <summary>Of the given variants, those whose newest day from the source was imported at or after the given time.</summary>
    Task<IReadOnlySet<int>> ReadFreshVariantsAsync(string sourceName, IReadOnlyList<int> variantIdentifiers, DateTime importedSinceUtc, CancellationToken cancellationToken);

    /// <summary>Adds the hero and the set to the attributes of the variant's item; an item without attributes stays as it is.</summary>
    Task WriteOutfitAsync(int variantIdentifier, SourceItemOutfit outfit, CancellationToken cancellationToken);

    /// <summary>The progress kept between runs; null before the first run ended.</summary>
    Task<string?> ReadProgressAsync(CancellationToken cancellationToken);

    Task WriteProgressAsync(string progress, DateTime nowUtc, CancellationToken cancellationToken);
}
