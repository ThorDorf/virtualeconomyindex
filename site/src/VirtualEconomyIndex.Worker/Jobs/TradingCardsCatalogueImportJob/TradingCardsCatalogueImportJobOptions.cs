using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsCatalogueImportJob;

/// <summary>The settings of <see cref="TradingCardsCatalogueImportJobBase"/> outside its schedule, bound under the connector name.</summary>
public sealed class TradingCardsCatalogueImportJobOptions : IValidatableObject
{
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The address of the picture of an item, with <c>{0}</c> for what names it at the source; null for none.</summary>
    public string? PictureAddressPattern { get; set; }

    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    [Range(1, 1000)]
    public int BatchSize { get; set; }

    /// <summary>This many cards of a set are followed, the most valuable first. A card once followed stays, so the list can grow longer.</summary>
    [Range(1, 1000)]
    public int MaximumCardsPerSet { get; set; }

    /// <summary>Up to this many cards of a set are followed when each costs at least <see cref="ValuableCardPriceUnitedStatesDollars"/>. 0 leaves it at <see cref="MaximumCardsPerSet"/>.</summary>
    [Range(0, 1000)]
    public int MaximumValuableCardsPerSet { get; set; }

    /// <summary>The lowest market price, in United States dollars, of the cards followed beyond <see cref="MaximumCardsPerSet"/>.</summary>
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal ValuableCardPriceUnitedStatesDollars { get; set; }

    /// <summary>The kinds of sealed products that are followed, each as a category of its own. The first kind whose pattern fits a name counts, and a product of no kind is not followed.</summary>
    [Required]
    public IReadOnlyList<SealedProductKindOptions> SealedProductKinds { get; set; } = [];

    /// <summary>The lowest market price, in United States dollars, at which a sealed product is worth following.</summary>
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal SealedProductMinimumPriceUnitedStatesDollars { get; set; }

    /// <summary>Groups of the source that are no set, so their products are shown without one.</summary>
    [Required]
    public IReadOnlyList<string> GroupsThatAreNoSet { get; set; } = [];

    /// <summary>A set with fewer cards than this above the minimum price gets no list of its own, so none of its cards is followed.</summary>
    [Range(1, 1000)]
    public int MinimumCardsPerSet { get; set; }

    /// <summary>The lowest market price, in United States dollars, at which a card is worth following.</summary>
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal MinimumPriceUnitedStatesDollars { get; set; }

    /// <summary>A new set is taken in this many days after its release, once its prices have settled.</summary>
    [Range(0, 365)]
    public int DaysAfterRelease { get; set; }

    /// <summary>Of every set released on this day or later all cards are listed on its page, also the cheap ones without a page of their own. Null for none.</summary>
    public DateOnly? CompleteSetsReleasedFrom { get; set; }

    /// <summary>The finishes in the order in which one is the main price of a card. A finish not named comes last.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> FinishOrder { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var results = new List<ValidationResult>();
        foreach (var kind in SealedProductKinds)
        {
            Validator.TryValidateObject(kind, new ValidationContext(kind), results, validateAllProperties: true);
        }

        return results;
    }
}

/// <summary>One kind of sealed product.</summary>
public sealed class SealedProductKindOptions
{
    /// <summary>The name of the category, such as <c>Booster Boxes</c>.</summary>
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>The regular expression a product name of this kind fits; upper and lower case count as the same.</summary>
    [Required]
    public string NamePattern { get; set; } = string.Empty;

    /// <summary>For a kind that must be recognised before the others and still stands below them, such as cases of booster boxes.</summary>
    public bool IsShownLast { get; set; }
}
