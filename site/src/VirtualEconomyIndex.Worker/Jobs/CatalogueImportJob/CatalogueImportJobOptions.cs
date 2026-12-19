using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// The settings of <see cref="CatalogueImportJob"/> outside its schedule (<c>Jobs:CatalogueImportJob</c>), from the
/// section <c>CatalogueImport</c> of the fragment <c>Worker.CatalogueImportJob.json</c>.
/// </summary>
public sealed partial class CatalogueImportJobOptions : IValidatableObject
{
    public const string SectionName = "CatalogueImport";

    /// <summary><c>CatalogueImport:GameSlug</c>: the <c>games.slug</c> the catalogue belongs to (<c>cs2</c>).</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary><c>CatalogueImport:BatchSize</c>: items written per transaction by the item and variant steps (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; } = 250;

    /// <summary><c>CatalogueImport:KnifeCategorySourceKey</c>: the source's weapon category whose skins are of class <c>Knife</c>.</summary>
    [Required]
    public string KnifeCategorySourceKey { get; set; } = string.Empty;

    /// <summary><c>CatalogueImport:GlovesCategorySourceKey</c>: the source's weapon category whose skins are of class <c>Gloves</c>.</summary>
    [Required]
    public string GlovesCategorySourceKey { get; set; } = string.Empty;

    /// <summary>
    /// <c>CatalogueImport:Rarities:&lt;rarity key&gt;</c>: colour and sort order of each rarity, because the snapshot carries
    /// only the key and the name of a rarity.
    /// </summary>
    public Dictionary<string, CatalogueImportRarityOptions> Rarities { get; set; } = new(StringComparer.Ordinal);

    /// <summary><c>CatalogueImport:UnknownRarityColourHex</c>: the colour of a rarity key that <see cref="Rarities"/> does not list.</summary>
    [Required]
    [RegularExpression(ColourHexPattern)]
    public string UnknownRarityColourHex { get; set; } = string.Empty;

    /// <summary><c>CatalogueImport:UnknownRaritySortOrder</c>: the sort order of a rarity key that <see cref="Rarities"/> does not list.</summary>
    [Range(short.MinValue, short.MaxValue)]
    public int UnknownRaritySortOrder { get; set; }

    private const string ColourHexPattern = "^#[0-9a-fA-F]{6}$";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var (rarityKey, rarity) in Rarities)
        {
            if (rarity is null || !ColourHex().IsMatch(rarity.ColourHex ?? string.Empty))
            {
                yield return new ValidationResult(
                    $"CatalogueImport:Rarities:{rarityKey}:ColourHex must be a colour such as #4b69ff.",
                    [nameof(Rarities)]);
            }
            else if (rarity.SortOrder is < short.MinValue or > short.MaxValue)
            {
                yield return new ValidationResult(
                    $"CatalogueImport:Rarities:{rarityKey}:SortOrder must fit a SMALLINT.",
                    [nameof(Rarities)]);
            }
        }
    }

    [GeneratedRegex(ColourHexPattern, RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ColourHex();
}

/// <summary>One entry of <c>CatalogueImport:Rarities</c>.</summary>
public sealed class CatalogueImportRarityOptions
{
    /// <summary><c>rarities.colour_hex</c>, for example <c>#4b69ff</c>.</summary>
    public string ColourHex { get; set; } = string.Empty;

    /// <summary><c>rarities.sort_order</c>: the grade, lowest first.</summary>
    public int SortOrder { get; set; }
}
