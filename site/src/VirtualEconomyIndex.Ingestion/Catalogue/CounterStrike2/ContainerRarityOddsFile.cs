using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>
/// The tier probabilities of a case (product specification section 4.1), kept in <c>ContainerRarityOdds.json</c> next to
/// this class. <see cref="SourceUrl"/> and <see cref="VerifiedOnDate"/> stay empty until the published odds were read on an official page.
/// </summary>
public sealed class ContainerRarityOddsFile
{
    public const string FileName = "ContainerRarityOdds.json";

    private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNameCaseInsensitive = true };

    [JsonPropertyName("version")]
    public int Version { get; init; }

    [JsonPropertyName("sourceUrl")]
    public string SourceUrl { get; init; } = string.Empty;

    [JsonPropertyName("verifiedOnDate")]
    public string VerifiedOnDate { get; init; } = string.Empty;

    /// <summary>Probability of each tier: <c>MilSpec</c>, <c>Restricted</c>, <c>Classified</c>, <c>Covert</c>, <c>RareSpecial</c>.</summary>
    [JsonPropertyName("odds")]
    public IReadOnlyDictionary<string, decimal> Odds { get; init; } = new Dictionary<string, decimal>();

    [JsonPropertyName("statTrakProbability")]
    public decimal StatTrakProbability { get; init; }

    /// <summary>Loads the file at <paramref name="path"/>.</summary>
    public static ContainerRarityOddsFile Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using FileStream stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<ContainerRarityOddsFile>(stream, SerializerOptions)
            ?? throw new InvalidDataException($"The file {path} is empty.");
    }

    /// <summary>Loads the copy in the output folder, <c>Catalogue/CounterStrike2/ContainerRarityOdds.json</c>.</summary>
    public static ContainerRarityOddsFile LoadFromOutputDirectory() =>
        Load(Path.Combine(AppContext.BaseDirectory, "Catalogue", "CounterStrike2", FileName));
}
