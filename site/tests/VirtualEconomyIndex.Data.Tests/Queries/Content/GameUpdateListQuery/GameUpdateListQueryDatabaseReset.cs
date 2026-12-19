using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Content.GameUpdateListQuery;

/// <summary>Loads the sample data again when <see cref="GameUpdateListQueryTests"/> has finished, because one of its tests adds rows.</summary>
public sealed class GameUpdateListQueryDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
