using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MagicTheGatheringCatalogueImportJob;

public sealed class PilotCardListStoreTests : IDisposable
{
    private readonly TemporaryConnectorDataDirectory directory = new();
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 22, 0, 0, 0, TimeSpan.Zero));

    private DateTime Deadline => clock.GetUtcNow().UtcDateTime.AddSeconds(45);

    public void Dispose() => directory.Dispose();

    [Fact]
    public async Task TheCardsAreChosenFromTheNewestPreparedFileAndFrozen()
    {
        WriteBulkFile("20260101000000", "not a bulk file");
        WriteBulkFile("20260601000000", File.ReadAllText(ExtractPath()));
        File.WriteAllBytes(Path.Combine(directory.Path, "default-cards-20270101000000.jsonl.gz"), [1, 2, 3]); // downloaded, not yet checked: no staged file
        var store = CreateStore(maximumCards: 5, minimumCards: 5);
        Assert.Null(await store.ReadAsync(CancellationToken.None));

        var chosen = await store.SelectAsync(Deadline, CancellationToken.None);

        Assert.Equal(["Birds of Paradise", "Wrath of God", "Brainstorm", "Sol Ring", "Path to Exile"], chosen!.Select(card => card.Name));
        var frozen = await CreateStore(maximumCards: 2, minimumCards: 1).ReadAsync(CancellationToken.None);
        Assert.Equal(chosen!.Select(card => card.ScryfallIdentifier), frozen!.Select(card => card.ScryfallIdentifier));
    }

    [Fact]
    public async Task WithoutAPreparedFileNothingIsChosen()
    {
        Assert.Null(await CreateStore(5, 5).SelectAsync(Deadline, CancellationToken.None));
        Assert.Empty(Directory.GetFiles(directory.Path));
    }

    [Fact]
    public async Task FewerCardsThanTheMinimumFreezesNothing()
    {
        WriteBulkFile("20260601000000", File.ReadAllText(ExtractPath()));
        var store = CreateStore(400, 300);

        await Assert.ThrowsAsync<PilotCardSelectionException>(() => store.SelectAsync(Deadline, CancellationToken.None));

        Assert.Null(await store.ReadAsync(CancellationToken.None));
    }

    [Fact]
    public async Task AFileThatDoesNotFitInTheStepFreezesNothing()
    {
        WriteBulkFile("20260601000000", File.ReadAllText(ExtractPath()));
        var store = CreateStore(5, 5);

        await Assert.ThrowsAsync<TimeoutException>(() => store.SelectAsync(clock.GetUtcNow().UtcDateTime, CancellationToken.None));

        Assert.Null(await store.ReadAsync(CancellationToken.None));
    }

    private PilotCardListStore CreateStore(int maximumCards, int minimumCards) =>
        new(
            directory,
            Options.Create(new MagicTheGatheringCatalogueImportJobOptions
            {
                MaximumCards = maximumCards,
                MinimumCards = minimumCards,
                MinimumPriceUnitedStatesDollars = 1.00m,
            }),
            clock);

    private void WriteBulkFile(string stamp, string text)
    {
        using (var file = File.Create(Path.Combine(directory.Path, $"default-cards-{stamp}.jsonl.gz")))
        using (var gzip = new GZipStream(file, CompressionLevel.Fastest))
        {
            gzip.Write(Encoding.UTF8.GetBytes(text));
        }

        File.WriteAllText(Path.Combine(directory.Path, $"staged-{stamp}.jsonl"), string.Empty);
    }

    private static string ExtractPath([CallerFilePath] string path = "") =>
        Path.Combine(Path.GetDirectoryName(path)!, "Fixtures", "default-cards-extract.jsonl");
}

/// <summary>One folder of its own for the Scryfall files, deleted with the test.</summary>
internal sealed class TemporaryConnectorDataDirectory : IConnectorDataDirectory, IDisposable
{
    public TemporaryConnectorDataDirectory() => Directory.CreateDirectory(Path);

    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "magic-" + Guid.NewGuid().ToString("N"));

    public string GetDirectory(string connectorName) => Path;

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
