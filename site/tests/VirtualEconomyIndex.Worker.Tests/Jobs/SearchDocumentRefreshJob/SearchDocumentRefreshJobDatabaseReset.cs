using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SearchDocumentRefreshJob;

/// <summary>Loads the sample data again when <see cref="SearchDocumentRefreshJobIntegrationTests"/> has finished, because its tests change rows.</summary>
public sealed class SearchDocumentRefreshJobDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
