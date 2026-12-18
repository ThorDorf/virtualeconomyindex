using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.PriceHistoryQuery;

/// <summary>Loads the sample data again when <see cref="PriceHistoryQueryTests"/> has finished, because some of its tests change rows.</summary>
public sealed class PriceHistoryQueryDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
