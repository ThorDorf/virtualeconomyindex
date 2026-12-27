using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>Keeps the monthly prices of the runes in one file in the folder of their connector, which a publish never touches.</summary>
public sealed class RuneMonthsStore(IConnectorDataDirectory directory, IOptions<SpellCostOptions> options)
{
    private const string FileName = "spell-runes.json";

    private string FilePath => Path.Combine(directory.GetDirectory(options.Value.ConnectorName), FileName);

    /// <summary>Null while nothing is collected.</summary>
    public async Task<RuneMonths?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(FilePath))
        {
            return null;
        }

        await using var file = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<RuneMonths>(file, cancellationToken: cancellationToken);
    }

    public async Task WriteAsync(RuneMonths months, CancellationToken cancellationToken)
    {
        // Written beside its place and then moved, so nobody reads half a file.
        var temporaryPath = FilePath + "." + Path.GetRandomFileName();
        await File.WriteAllBytesAsync(temporaryPath, JsonSerializer.SerializeToUtf8Bytes(months), cancellationToken);
        File.Move(temporaryPath, FilePath, overwrite: true);
    }
}
