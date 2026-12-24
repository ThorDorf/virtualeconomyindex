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

    /// <summary>The variants the wear filter offers, best first. Only items that come in different wears have them.</summary>
    public IList<string> ExteriorSlugs { get; init; } = ["factory-new", "minimal-wear", "field-tested", "well-worn", "battle-scarred"];

    /// <summary>Other lists of the game at the end of a list.</summary>
    [Range(1, 12)]
    public int NeighbourCount { get; set; } = 4;

    /// <summary>At most this many categories are looked at to find them, because each one is a read of its own.</summary>
    [Range(1, 50)]
    public int NeighbourCandidateCount { get; set; } = 8;

    /// <summary>The most valuable items read of each: enough for a fan of cards, or to find one with a picture.</summary>
    [Range(1, 50)]
    public int NeighbourItemCount { get; set; } = 5;

    /// <summary>The games whose items come in the wears of <see cref="ExteriorSlugs"/>.</summary>
    public IList<string> GamesWithExteriors { get; init; } = ["cs2"];

    /// <summary>The most groups in the picture row of a list without groups of its own, such as the sets of a card game.</summary>
    [Range(2, 100)]
    public int MaximumGroups { get; set; } = 24;

    /// <summary>The price choices shown where the slider does not work, without JavaScript.</summary>
    [Range(2, 8)]
    public int PriceBandCount { get; set; } = 4;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PageSize > 0 && ReadBlockSize % PageSize != 0)
        {
            yield return new ValidationResult("ReadBlockSize must be a multiple of PageSize.", [nameof(ReadBlockSize)]);
        }
    }
}
