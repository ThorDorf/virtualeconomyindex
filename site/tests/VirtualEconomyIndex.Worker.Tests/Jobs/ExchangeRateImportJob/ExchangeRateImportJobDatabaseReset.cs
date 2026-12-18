using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ExchangeRateImportJob;

/// <summary>Loads the sample data again when <see cref="ExchangeRateImportJobTests"/> has finished, because its tests change rows.</summary>
public sealed class ExchangeRateImportJobDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
