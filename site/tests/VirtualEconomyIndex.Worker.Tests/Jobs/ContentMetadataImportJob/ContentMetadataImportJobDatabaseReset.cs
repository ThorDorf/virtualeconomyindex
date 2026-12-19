using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ContentMetadataImportJob;

/// <summary>Loads the sample data again when <see cref="ContentMetadataImportJobIntegrationTests"/> has finished, because its tests change rows.</summary>
public sealed class ContentMetadataImportJobDatabaseReset : IAsyncLifetime
{
    public DatabaseFixture? Fixture { get; set; }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
}
