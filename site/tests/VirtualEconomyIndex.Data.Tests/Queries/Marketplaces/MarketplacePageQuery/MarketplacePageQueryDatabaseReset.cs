using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Marketplaces.MarketplacePageQuery;

/// <summary>Loads the sample data again when <see cref="MarketplacePageQueryTests"/> has finished, because some of its tests change rows.</summary>
public sealed class MarketplacePageQueryDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
