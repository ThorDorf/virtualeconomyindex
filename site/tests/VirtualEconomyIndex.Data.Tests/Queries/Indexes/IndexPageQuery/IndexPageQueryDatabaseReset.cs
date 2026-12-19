using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Indexes.IndexPageQuery;

/// <summary>Loads the sample data again when <see cref="IndexPageQueryTests"/> has finished, because some of its tests change rows.</summary>
public sealed class IndexPageQueryDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
