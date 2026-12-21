using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ExchangeRateHistoryImportJob;

/// <summary>Loads the sample data again when <see cref="ExchangeRateHistoryImportJobTests"/> has finished, because its tests change rows.</summary>
public sealed class ExchangeRateHistoryImportJobDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
