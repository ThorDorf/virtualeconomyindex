using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>Loads the sample data again after <see cref="ConnectorPollingJobIntegrationTests"/> has finished.</summary>
public sealed class ConnectorPollingJobDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
