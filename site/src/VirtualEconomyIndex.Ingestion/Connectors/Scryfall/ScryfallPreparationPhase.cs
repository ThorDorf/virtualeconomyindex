namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>The phase of a Scryfall snapshot preparation (task EXP-042 step 3, cursor field <c>Phase</c>).</summary>
public enum ScryfallPreparationPhase
{
    /// <summary>The gzip file is being downloaded in <c>Range</c> blocks.</summary>
    Downloading,

    /// <summary>The complete gzip file is being decompressed into the JSON Lines file.</summary>
    Decompressing,

    /// <summary>The decompressed file is being read into the compact staged file.</summary>
    Reading,

    /// <summary>The staged file is complete.</summary>
    Ready,
}
