using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>
/// Settings of the container, collection and release steps of <c>CatalogueImportJob</c> (task ING-021), section
/// <c>CatalogueImport:Containers</c>. Every value has the default that the task states; a deployment overrides a key by
/// configuration.
/// </summary>
public sealed class CatalogueContainerImportOptions
{
    public const string SectionName = "CatalogueImport:Containers";

    /// <summary>
    /// Path of the container odds file (<c>ContainerRarityOdds.json</c>). Empty means the copy in the output folder,
    /// <c>Catalogue/CounterStrike2/ContainerRarityOdds.json</c>.
    /// </summary>
    public string OddsFilePath { get; set; } = string.Empty;

    /// <summary>
    /// The <c>rarities.rarity_key</c> that stands for each tier of the odds file (<c>MilSpec</c>, <c>Restricted</c>,
    /// <c>Classified</c>, <c>Covert</c>, <c>RareSpecial</c>). A tier with no entry is not stored: the source gives a case's
    /// rare special items (knives, gloves) the rarity of Covert, and <c>container_rarity_odds</c> holds one row per rarity,
    /// so those items get the rarity of the <c>RareSpecial</c> entry inside a container. The import creates that rarity.
    /// </summary>
    public Dictionary<string, string> OddsTierRarityKeys { get; set; } = new(StringComparer.Ordinal)
    {
        ["MilSpec"] = "rarity_rare_weapon",
        ["Restricted"] = "rarity_mythical_weapon",
        ["Classified"] = "rarity_legendary_weapon",
        ["Covert"] = "rarity_ancient_weapon",
        ["RareSpecial"] = "rarity_rare_special",
    };

    /// <summary>The name of the rarity the import creates for the <c>RareSpecial</c> tier.</summary>
    [Required]
    public string RareSpecialName { get; set; } = "Rare Special Item";

    /// <summary>The colour of that rarity: the gold the game uses.</summary>
    [RegularExpression("^#[0-9a-f]{6}$")]
    public string RareSpecialColourHex { get; set; } = "#ffd700";

    /// <summary>The place of that rarity after every weapon rarity.</summary>
    [Range(0, short.MaxValue)]
    public int RareSpecialSortOrder { get; set; } = 100;

    /// <summary>The odds of all tiers of the file must add up to 1 within this tolerance.</summary>
    [Range(0.0, 1.0)]
    public decimal OddsSumTolerance { get; set; } = 0.0001m;

    /// <summary>Rows added to a table before the changes are saved (inside the step's transaction).</summary>
    [Range(1, 1000)]
    public int InsertBatchSize { get; set; } = 1000;
}
