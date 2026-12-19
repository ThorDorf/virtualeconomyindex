using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>Loads and checks the tier probabilities of <c>ContainerRarityOdds.json</c> (the values are never written in code).</summary>
public sealed class ContainerRarityOddsProvider(IOptions<CatalogueContainerImportOptions> options)
{
    /// <exception cref="CatalogueImportException">The file is missing, or its tiers do not add up to 1 within the tolerance.</exception>
    public ContainerRarityOddsFile Load()
    {
        var settings = options.Value;
        ContainerRarityOddsFile file;
        try
        {
            file = string.IsNullOrWhiteSpace(settings.OddsFilePath)
                ? ContainerRarityOddsFile.LoadFromOutputDirectory()
                : ContainerRarityOddsFile.Load(settings.OddsFilePath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        {
            throw new CatalogueImportException(
                $"The container odds file could not be read ({exception.Message}). Set CatalogueImport:Containers:OddsFilePath or copy Catalogue/CounterStrike2/ContainerRarityOdds.json to the output folder.");
        }

        var total = file.Odds.Values.Sum();
        if (Math.Abs(total - 1m) > settings.OddsSumTolerance)
        {
            throw new CatalogueImportException(string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"The tier odds of the container odds file add up to {total}, not 1 (tolerance {settings.OddsSumTolerance})."));
        }

        return file;
    }
}
