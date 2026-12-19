using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Marketplaces.MarketplaceVersusQuery;

/// <summary>Loads the sample data again when <see cref="MarketplaceVersusQueryTests"/> has finished, because some of its tests change rows.</summary>
public sealed class MarketplaceVersusQueryDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
