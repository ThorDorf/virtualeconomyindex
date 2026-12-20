using System.IO.Compression;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

/// <summary>
/// <c>--select-magic-pilot-cards</c> (EXP-043 step 2): applies <see cref="PilotCardSelector"/> once to the newest complete
/// <c>default-cards-&lt;stamp&gt;.jsonl.gz</c> in the Scryfall connector folder and writes the frozen list
/// <c>pilot-cards.json</c>, which is committed (URL-5). The file is read through <see cref="GZipStream"/> line by line, one
/// card object per line, never loaded whole. Options: <c>--input &lt;path&gt;</c> reads that file instead of the newest one in the
/// connector folder, <c>--output &lt;path&gt;</c> writes elsewhere, <c>--overwrite</c> replaces an existing list (the frozen list
/// is otherwise never overwritten). Exit codes: 0 written, 1 refused (nothing written), 2 wrong arguments.
/// </summary>
public sealed class SelectMagicPilotCardsHostCommand(
    IConnectorDataDirectory connectorDataDirectory,
    IOptions<MagicTheGatheringCatalogueImportJobOptions> options) : IHostCommand
{
    public const string CommandName = "select-magic-pilot-cards";

    public const int SuccessExitCode = 0;

    public const int RefusedExitCode = 1;

    public const int WrongArgumentsExitCode = 2;

    public const string InputFlag = "--input";

    public const string OutputFlag = "--output";

    public const string OverwriteFlag = "--overwrite";

    public string Name => CommandName;

    public Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        RunAsync(arguments, Console.Out, cancellationToken);

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);

        var settings = options.Value;
        string? inputPath = null;
        string? outputPath = null;
        var overwrite = false;
        for (var position = 0; position < arguments.Count; position++)
        {
            switch (arguments[position])
            {
                case InputFlag when inputPath is null && position + 1 < arguments.Count:
                    inputPath = arguments[++position];
                    break;
                case OutputFlag when outputPath is null && position + 1 < arguments.Count:
                    outputPath = arguments[++position];
                    break;
                case OverwriteFlag when !overwrite:
                    overwrite = true;
                    break;
                default:
                    await output.WriteLineAsync($"Usage: --{CommandName} [{InputFlag} <file.jsonl.gz>] [{OutputFlag} <pilot-cards.json>] [{OverwriteFlag}]");
                    return WrongArgumentsExitCode;
            }
        }

        outputPath ??= settings.PilotCardsOutputPath;
        if (File.Exists(outputPath) && !overwrite)
        {
            await output.WriteLineAsync($"Refused: '{outputPath}' exists. The pilot list is frozen (URL-5); pass {OverwriteFlag} only to replace it before it was ever imported.");
            return RefusedExitCode;
        }

        if (inputPath is null)
        {
            var folder = connectorDataDirectory.GetDirectory(settings.ConnectorDirectoryName);
            inputPath = FindNewestCompleteDownload(folder, settings.DownloadedFilePattern);
            if (inputPath is null)
            {
                await output.WriteLineAsync(
                    $"Refused: no complete file '{settings.DownloadedFilePattern}' exists in '{folder}'. The Scryfall connector must complete one preparation first.");
                return RefusedExitCode;
            }
        }
        else if (!File.Exists(inputPath))
        {
            await output.WriteLineAsync($"Refused: the input file '{inputPath}' does not exist.");
            return RefusedExitCode;
        }

        IReadOnlyList<PilotCard> cards;
        try
        {
            await using var file = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            cards = await SelectAsync(file, new PilotCardSelectionOptions(settings.MinimumPriceUnitedStatesDollars, settings.MaximumCards, settings.MinimumCards), cancellationToken);
        }
        catch (PilotCardSelectionException exception)
        {
            await output.WriteLineAsync($"Refused: {exception.Message}");
            return RefusedExitCode;
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException)
        {
            await output.WriteLineAsync($"Refused: '{inputPath}' is not a valid Scryfall bulk file: {exception.Message}");
            return RefusedExitCode;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(outputPath, PilotCardList.Serialize(cards), cancellationToken);
        await output.WriteLineAsync($"Wrote {cards.Count} cards from '{Path.GetFileName(inputPath)}' to '{outputPath}'. Commit the file; it never changes afterwards.");
        return SuccessExitCode;
    }

    /// <summary>
    /// Applies the selection rule to a gzip-compressed JSON Lines stream: one card object per line, blank lines skipped,
    /// each line parsed on its own; the stream is read forward once.
    /// </summary>
    /// <exception cref="FormatException">A line is not one valid card object.</exception>
    /// <exception cref="PilotCardSelectionException">Fewer cards than the minimum were found.</exception>
    public static async Task<IReadOnlyList<PilotCard>> SelectAsync(Stream compressedLines, PilotCardSelectionOptions selectionOptions, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(compressedLines);
        ArgumentNullException.ThrowIfNull(selectionOptions);

        var selector = new PilotCardSelector(selectionOptions);
        await using var decompressed = new GZipStream(compressedLines, CompressionMode.Decompress, leaveOpen: true);
        using var reader = new StreamReader(decompressed, System.Text.Encoding.UTF8);
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            selector.Add(ScryfallCardLineParser.Parse(line));
        }

        return selector.Select();
    }

    /// <summary>The file of the folder that matches the pattern and has the greatest <c>&lt;stamp&gt;</c> (the stamp is fixed-width, so the names order as text); null when none.</summary>
    public static string? FindNewestCompleteDownload(string folder, string pattern)
    {
        return Directory.EnumerateFiles(folder, pattern)
            .Where(path => !path.EndsWith(".partial", StringComparison.Ordinal))
            .OrderByDescending(Path.GetFileName, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
