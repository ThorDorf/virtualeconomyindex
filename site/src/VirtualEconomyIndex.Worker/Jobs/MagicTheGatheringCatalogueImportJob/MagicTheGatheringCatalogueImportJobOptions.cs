using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

/// <summary>
/// The settings of <see cref="MagicTheGatheringCatalogueImportJob"/> and of the command <c>select-magic-pilot-cards</c> outside
/// the schedule (<c>Jobs:MagicTheGatheringCatalogueImportJob</c>), from the section <c>CatalogueImport:MagicTheGathering</c> of the
/// fragment <c>Worker.MagicTheGatheringCatalogueImportJob.json</c>.
/// </summary>
public sealed class MagicTheGatheringCatalogueImportJobOptions : IValidatableObject
{
    public const string SectionName = "CatalogueImport:MagicTheGathering";

    /// <summary><c>games.slug</c> of the game the cards belong to (<c>mtg</c>). The job does nothing while no such row exists.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary><c>item_classes.class_key</c> of the cards in that game (<c>Card</c>).</summary>
    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of the price source whose card identifiers go into <c>marketplace_variant_mappings</c> (<c>scryfall</c>).</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>Cards written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; } = 100;

    /// <summary>The most cards the selection takes (400).</summary>
    [Range(1, 10000)]
    public int MaximumCards { get; set; }

    /// <summary>Fewer cards than this is an error (300).</summary>
    [Range(1, 10000)]
    public int MinimumCards { get; set; }

    /// <summary>The smallest <c>prices.usd</c> of a candidate printing (1.00).</summary>
    [Range(0, 1000000)]
    public decimal MinimumPriceUnitedStatesDollars { get; set; }

    /// <summary>
    /// Where the job reads the frozen list <c>pilot-cards.json</c>: a path relative to the application's base directory, or absolute.
    /// </summary>
    [Required]
    public string PilotCardsFilePath { get; set; } = string.Empty;

    /// <summary>
    /// Where the command writes the list: a path relative to the working directory (the repository root), or absolute.
    /// </summary>
    [Required]
    public string PilotCardsOutputPath { get; set; } = string.Empty;

    /// <summary>The name of the connector folder (<c>Scryfall</c>) under <c>Storage:ConnectorDataDirectory</c> that holds the downloaded bulk file.</summary>
    [Required]
    public string ConnectorDirectoryName { get; set; } = string.Empty;

    /// <summary>The search pattern of the complete download in that folder (<c>default-cards-*.jsonl.gz</c>; a name ending in <c>.partial</c> never matches).</summary>
    [Required]
    public string DownloadedFilePattern { get; set; } = string.Empty;

    /// <summary>The rarities to create, by Scryfall rarity key: name, colour and sort order.</summary>
    public Dictionary<string, MagicTheGatheringRarityOptions> Rarities { get; set; } = new(StringComparer.Ordinal);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinimumCards > MaximumCards)
        {
            yield return new ValidationResult("MinimumCards must not exceed MaximumCards.", [nameof(MinimumCards)]);
        }

        foreach (var (rarityKey, rarity) in Rarities)
        {
            if (rarity is null || string.IsNullOrWhiteSpace(rarity.Name) || string.IsNullOrWhiteSpace(rarity.ColourHex))
            {
                yield return new ValidationResult($"CatalogueImport:MagicTheGathering:Rarities:{rarityKey} needs a Name and a ColourHex.", [nameof(Rarities)]);
            }
        }
    }
}

/// <summary>One entry of <c>CatalogueImport:MagicTheGathering:Rarities</c>.</summary>
public sealed class MagicTheGatheringRarityOptions
{
    /// <summary><c>rarities.name</c>, for example <c>Mythic rare</c>.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary><c>rarities.colour_hex</c>, for example <c>#bf4427</c>.</summary>
    public string ColourHex { get; set; } = string.Empty;

    /// <summary><c>rarities.sort_order</c>, lowest first.</summary>
    public int SortOrder { get; set; }
}
