using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;

/// <summary>
/// The settings of <see cref="MagicTheGatheringCatalogueImportJob"/> outside the schedule (<c>Jobs:MagicTheGatheringCatalogueImportJob</c>), from the section <c>CatalogueImport:MagicTheGathering</c> of the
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

    /// <summary>The smallest <c>prices.usd</c> of a chosen printing (1.00); cards that cost less are left out.</summary>
    [Range(0, 1000000)]
    public decimal MinimumPriceUnitedStatesDollars { get; set; }

    /// <summary>The Scryfall kinds of set whose printings are never chosen, such as <c>box</c> (Secret Lair) and <c>memorabilia</c>.</summary>
    public List<string> ExcludedSetTypes { get; } = [];

    /// <summary>Scryfall codes of single sets whose printings are never chosen, such as <c>sum</c> (Summer Magic).</summary>
    public List<string> ExcludedSetCodes { get; } = [];

    /// <summary>A printing younger than this is chosen only when the card has no older one, so that a year of past prices exists (365).</summary>
    [Range(0, 36500)]
    public int PreferredPrintingAgeDays { get; set; }

    /// <summary>The address of the unaltered picture of a printing: {0} and {1} are the first two characters of its Scryfall identifier, {2} is the identifier.</summary>
    [Required]
    public string PictureAddressPattern { get; set; } = string.Empty;

    /// <summary>The address of the picture of one printing.</summary>
    public string PictureAddress(string scryfallIdentifier)
    {
        ArgumentException.ThrowIfNullOrEmpty(scryfallIdentifier);
        return string.Format(CultureInfo.InvariantCulture, PictureAddressPattern, scryfallIdentifier[0], scryfallIdentifier[1], scryfallIdentifier);
    }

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
