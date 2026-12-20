using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

/// <summary>Gives the job the frozen list of pilot cards (URL-5: the import reads the committed list, never the rule).</summary>
public interface IPilotCardListSource
{
    /// <exception cref="InvalidOperationException">The list does not exist or is not a valid list.</exception>
    Task<IReadOnlyList<PilotCard>> ReadAsync(CancellationToken cancellationToken);
}

/// <summary>Reads <c>CatalogueImport:MagicTheGathering:PilotCardsFilePath</c>.</summary>
public sealed class FilePilotCardListSource(IOptions<MagicTheGatheringCatalogueImportJobOptions> options) : IPilotCardListSource
{
    public async Task<IReadOnlyList<PilotCard>> ReadAsync(CancellationToken cancellationToken)
    {
        var configuredPath = options.Value.PilotCardsFilePath;
        var path = Path.IsPathRooted(configuredPath) ? configuredPath : Path.Combine(AppContext.BaseDirectory, configuredPath);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"The pilot card list '{path}' does not exist (CatalogueImport:MagicTheGathering:PilotCardsFilePath).");
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        try
        {
            return PilotCardList.Deserialize(json);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException($"The pilot card list '{path}' is not valid: {exception.Message}", exception);
        }
    }
}
