using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.MarketplaceComparisonQuery;

/// <summary>Loads the sample data again when <see cref="MarketplaceComparisonQueryTests"/> has finished, because some of its tests change rows.</summary>
public sealed class MarketplaceComparisonQueryDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
