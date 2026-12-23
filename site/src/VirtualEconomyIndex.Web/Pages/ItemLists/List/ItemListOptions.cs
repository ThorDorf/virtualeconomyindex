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
    /// Rows read from the query at once. A list no longer than this is read whole, so its price range and group summary can
    /// be told; a longer one has neither, because <c>ItemListReadModel</c> holds no aggregates. A multiple of <see cref="PageSize"/>.
    /// </summary>
    [Range(1, 500)]
    public int ReadBlockSize { get; set; } = 500;

    /// <summary>The variants the wear filter offers, best first. Only items that come in different wears have them.</summary>
    public IList<string> ExteriorSlugs { get; init; } = ["factory-new", "minimal-wear", "field-tested", "well-worn", "battle-scarred"];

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
