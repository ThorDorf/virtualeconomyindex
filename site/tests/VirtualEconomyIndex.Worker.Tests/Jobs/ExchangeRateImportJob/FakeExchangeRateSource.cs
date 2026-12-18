using VirtualEconomyIndex.Ingestion.ExchangeRates;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ExchangeRateImportJob;

/// <summary>An <see cref="IExchangeRateSource"/> that returns the lists it is given and counts its calls.</summary>
internal sealed class FakeExchangeRateSource(IReadOnlyList<EuroReferenceRate> latest, IReadOnlyList<EuroReferenceRate>? lastNinetyDays = null) : IExchangeRateSource
{
    public int LatestCallCount { get; private set; }

    public int LastNinetyDaysCallCount { get; private set; }

    public Task<IReadOnlyList<EuroReferenceRate>> GetLatestAsync(CancellationToken cancellationToken)
    {
        LatestCallCount++;
        return Task.FromResult(latest);
    }

    public Task<IReadOnlyList<EuroReferenceRate>> GetLast90DaysAsync(CancellationToken cancellationToken)
    {
        LastNinetyDaysCallCount++;
        return Task.FromResult(lastNinetyDays ?? latest);
    }
}
