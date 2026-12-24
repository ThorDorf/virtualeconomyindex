using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJob.Evidence;

/// <summary>An in-memory <see cref="IPriceEvidenceStore"/>.</summary>
internal sealed class FakePriceEvidenceStore : IPriceEvidenceStore
{
    public Dictionary<int, PriceEvidenceVariant> Variants { get; } = [];

    public Dictionary<int, decimal> AverageSales { get; } = [];

    public Dictionary<int, decimal> MedianSales { get; } = [];

    public Dictionary<string, decimal> CheapestAsks { get; } = [];

    /// <summary>The ask before the last reading, whatever the moment.</summary>
    public decimal? EarlierAsk { get; set; }

    public DateTime? AskedAtUtc { get; private set; }

    public Task<IReadOnlyDictionary<int, PriceEvidenceVariant>> ReadVariantsAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        CancellationToken cancellationToken) => Task.FromResult<IReadOnlyDictionary<int, PriceEvidenceVariant>>(Variants);

    public Task<IReadOnlyDictionary<int, decimal>> ReadAverageSalesAsync(
        IReadOnlyCollection<int> variantIdentifiers,
        DateOnly sinceDate,
        CancellationToken cancellationToken) => Task.FromResult<IReadOnlyDictionary<int, decimal>>(AverageSales);

    public Task<IReadOnlyDictionary<int, decimal>> ReadMedianSalesAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        int minimumSales,
        CancellationToken cancellationToken) => Task.FromResult<IReadOnlyDictionary<int, decimal>>(MedianSales);

    public Task<IReadOnlyDictionary<string, decimal>> ReadCheapestAsksAsync(
        string gameSlug,
        string nameStart,
        DateTime sinceUtc,
        CancellationToken cancellationToken) => Task.FromResult<IReadOnlyDictionary<string, decimal>>(CheapestAsks);

    public Task<decimal?> ReadAskAtAsync(int variantIdentifier, short marketplaceIdentifier, DateTime atUtc, CancellationToken cancellationToken)
    {
        AskedAtUtc = atUtc;
        return Task.FromResult(EarlierAsk);
    }
}
