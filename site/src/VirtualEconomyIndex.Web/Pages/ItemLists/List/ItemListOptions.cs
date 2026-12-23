using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The <c>ItemList</c> configuration section (task WEB-019). The defaults need no configuration file.</summary>
public sealed class ItemListOptions : IValidatableObject
{
    public const string SectionName = "ItemList";

    /// <summary>Rows on one page of the table (product specification section 3.3).</summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 50;

    /// <summary>
    /// Rows read from the query at once. A list no longer than this is read whole, so its price range can
    /// be told; a longer one has none, because <c>ItemListReadModel</c> holds no aggregates. A multiple of <see cref="PageSize"/>.
    /// </summary>
    [Range(1, 500)]
    public int ReadBlockSize { get; set; } = 500;

    /// <summary>Other lists of the game at the end of a list.</summary>
    [Range(1, 12)]
    public int NeighbourCount { get; set; } = 4;

    /// <summary>At most this many categories are looked at to find them, because each one is a read of its own.</summary>
    [Range(1, 50)]
    public int NeighbourCandidateCount { get; set; } = 8;

    /// <summary>The most valuable items read of each: enough for a fan of cards, or to find one with a picture.</summary>
    [Range(1, 50)]
    public int NeighbourItemCount { get; set; } = 5;

    /// <summary>The catalogue rarity keys the rarity filter offers, lowest grade first.</summary>
    public IList<string> RarityKeys { get; init; } =
    [
        "rarity_common_weapon",
        "rarity_uncommon_weapon",
        "rarity_rare_weapon",
        "rarity_mythical_weapon",
        "rarity_legendary_weapon",
        "rarity_ancient_weapon",
        "rarity_contraband_weapon",
    ];

    /// <summary>The games whose items carry the rarities of <see cref="RarityKeys"/>; the lists of other games offer no rarity filter.</summary>
    public IList<string> GamesWithRarityFilter { get; init; } = ["cs2"];

    /// <summary>Top categories whose items have other rarities, so the rarity filter is not offered there.</summary>
    public IList<string> CategoriesWithoutRarityFilter { get; init; } = ["stickers", "agents", "charms", "containers", "members-items", "free-to-play-items"];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PageSize > 0 && ReadBlockSize % PageSize != 0)
        {
            yield return new ValidationResult("ReadBlockSize must be a multiple of PageSize.", [nameof(ReadBlockSize)]);
        }
    }
}
