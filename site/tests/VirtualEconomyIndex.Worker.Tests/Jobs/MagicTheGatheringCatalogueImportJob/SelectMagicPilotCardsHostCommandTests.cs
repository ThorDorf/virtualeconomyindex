using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MagicTheGatheringCatalogueImportJob;

public sealed class SelectMagicPilotCardsHostCommandTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "exp043-" + Guid.NewGuid().ToString("N"));

    public SelectMagicPilotCardsHostCommandTests()
    {
        Directory.CreateDirectory(Path.Combine(folder, "Scryfall"));
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task TheCommandReadsTheNewestCompleteGzipFileAndWritesTheList()
    {
        var connectorFolder = Path.Combine(folder, "Scryfall");
        await File.WriteAllBytesAsync(Path.Combine(connectorFolder, "default-cards-20260101000000.jsonl.gz"), Compress("not a bulk file"));
        await File.WriteAllBytesAsync(Path.Combine(connectorFolder, "default-cards-20270101000000.jsonl.gz.partial"), [1, 2, 3]);
        await File.WriteAllBytesAsync(Path.Combine(connectorFolder, "default-cards-20260601000000.jsonl.gz"), Compress(File.ReadAllText(ExtractPath())));
        var outputPath = Path.Combine(folder, "PilotCards", "pilot-cards.json");

        var writer = new StringWriter();
        var exitCode = await CreateCommand(maximumCards: 5, minimumCards: 5).RunAsync(["--output", outputPath], writer, CancellationToken.None);

        Assert.Equal(SelectMagicPilotCardsHostCommand.SuccessExitCode, exitCode);
        var cards = PilotCardList.Deserialize(await File.ReadAllTextAsync(outputPath));
        Assert.Equal(["Birds of Paradise", "Wrath of God", "Brainstorm", "Sol Ring", "Path to Exile"], cards.Select(card => card.Name));
        Assert.Contains("Wrote 5 cards from 'default-cards-20260601000000.jsonl.gz'", writer.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithoutADownloadedFileTheCommandNamesTheFolderAndWritesNothing()
    {
        var outputPath = Path.Combine(folder, "pilot-cards.json");
        await File.WriteAllBytesAsync(Path.Combine(folder, "Scryfall", "default-cards-20260601000000.jsonl.gz.partial"), [1]);

        var writer = new StringWriter();
        var exitCode = await CreateCommand(5, 5).RunAsync(["--output", outputPath], writer, CancellationToken.None);

        Assert.Equal(SelectMagicPilotCardsHostCommand.RefusedExitCode, exitCode);
        Assert.Contains(Path.Combine(folder, "Scryfall"), writer.ToString(), StringComparison.Ordinal);
        Assert.Contains("must complete one preparation first", writer.ToString(), StringComparison.Ordinal);
        Assert.False(File.Exists(outputPath));
    }

    [Fact]
    public async Task FewerCardsThanTheMinimumWritesNothing()
    {
        var inputPath = Path.Combine(folder, "bulk.jsonl.gz");
        await File.WriteAllBytesAsync(inputPath, Compress(File.ReadAllText(ExtractPath())));
        var outputPath = Path.Combine(folder, "pilot-cards.json");

        var exitCode = await CreateCommand(400, 300).RunAsync(["--input", inputPath, "--output", outputPath], new StringWriter(), CancellationToken.None);

        Assert.Equal(SelectMagicPilotCardsHostCommand.RefusedExitCode, exitCode);
        Assert.False(File.Exists(outputPath));
    }

    [Fact]
    public async Task AnExistingListIsNotOverwrittenWithoutTheFlag()
    {
        var inputPath = Path.Combine(folder, "bulk.jsonl.gz");
        await File.WriteAllBytesAsync(inputPath, Compress(File.ReadAllText(ExtractPath())));
        var outputPath = Path.Combine(folder, "pilot-cards.json");
        await File.WriteAllTextAsync(outputPath, "frozen");

        var refused = await CreateCommand(5, 5).RunAsync(["--input", inputPath, "--output", outputPath], new StringWriter(), CancellationToken.None);
        Assert.Equal(SelectMagicPilotCardsHostCommand.RefusedExitCode, refused);
        Assert.Equal("frozen", await File.ReadAllTextAsync(outputPath));

        var replaced = await CreateCommand(5, 5).RunAsync(["--input", inputPath, "--output", outputPath, "--overwrite"], new StringWriter(), CancellationToken.None);
        Assert.Equal(SelectMagicPilotCardsHostCommand.SuccessExitCode, replaced);
    }

    [Fact]
    public async Task ALineThatIsNotACardObjectRefusesTheFile()
    {
        var inputPath = Path.Combine(folder, "bulk.jsonl.gz");
        await File.WriteAllBytesAsync(inputPath, Compress("{\"id\":\"a\"}\n"));

        var exitCode = await CreateCommand(5, 5).RunAsync(["--input", inputPath, "--output", Path.Combine(folder, "out.json")], new StringWriter(), CancellationToken.None);

        Assert.Equal(SelectMagicPilotCardsHostCommand.RefusedExitCode, exitCode);
    }

    [Fact]
    public async Task UnknownArgumentsGiveTheUsage()
    {
        var exitCode = await CreateCommand(5, 5).RunAsync(["--nonsense"], new StringWriter(), CancellationToken.None);

        Assert.Equal(SelectMagicPilotCardsHostCommand.WrongArgumentsExitCode, exitCode);
    }

    [Fact]
    public async Task TheSelectionReadsTheStreamForwardOnlyAndSkipsBlankLines()
    {
        var text = "\n" + File.ReadAllText(ExtractPath()).Replace("\n", "\n\n", StringComparison.Ordinal);
        await using var stream = new ForwardOnlyStream(new MemoryStream(Compress(text)));

        var cards = await SelectMagicPilotCardsHostCommand.SelectAsync(stream, new PilotCardSelectionOptions(1.00m, 5, 5), CancellationToken.None);

        Assert.Equal(5, cards.Count);
    }

    [Fact]
    public void TheNewestStampWinsAndPartialFilesNeverMatch()
    {
        File.WriteAllText(Path.Combine(folder, "default-cards-20260101000000.jsonl.gz"), "x");
        File.WriteAllText(Path.Combine(folder, "default-cards-20260301000000.jsonl.gz"), "x");
        File.WriteAllText(Path.Combine(folder, "default-cards-20260401000000.jsonl.gz.partial"), "x");

        var newest = SelectMagicPilotCardsHostCommand.FindNewestCompleteDownload(folder, "default-cards-*.jsonl.gz");

        Assert.Equal("default-cards-20260301000000.jsonl.gz", Path.GetFileName(newest));
    }

    private SelectMagicPilotCardsHostCommand CreateCommand(int maximumCards, int minimumCards) =>
        new(
            new TestDirectory(folder),
            Options.Create(new MagicTheGatheringCatalogueImportJobOptions
            {
                MaximumCards = maximumCards,
                MinimumCards = minimumCards,
                MinimumPriceUnitedStatesDollars = 1.00m,
                ConnectorDirectoryName = "Scryfall",
                DownloadedFilePattern = "default-cards-*.jsonl.gz",
                PilotCardsOutputPath = Path.Combine(folder, "default-output.json"),
            }));

    private static byte[] Compress(string text)
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(text));
        }

        return buffer.ToArray();
    }

    private static string ExtractPath([CallerFilePath] string path = "") =>
        Path.Combine(Path.GetDirectoryName(path)!, "Fixtures", "default-cards-extract.jsonl");

    private sealed class TestDirectory(string root) : IConnectorDataDirectory
    {
        public string GetDirectory(string connectorName) => Path.Combine(root, connectorName);
    }

    /// <summary>Forbids <see cref="Stream.Length"/>, <see cref="Stream.Position"/> and seeking, as a download stream does.</summary>
    private sealed class ForwardOnlyStream(Stream inner) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);

        public override int Read(Span<byte> buffer) => inner.Read(buffer);

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => inner.ReadAsync(buffer, cancellationToken);

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
