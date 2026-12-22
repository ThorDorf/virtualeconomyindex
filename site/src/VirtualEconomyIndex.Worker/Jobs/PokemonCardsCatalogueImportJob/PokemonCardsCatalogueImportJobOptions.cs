using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsCatalogueImportJob;

/// <summary>The settings of <see cref="PokemonCardsCatalogueImportJob"/> outside its schedule, from the section <c>CatalogueImport:PokemonCards</c>.</summary>
public sealed class PokemonCardsCatalogueImportJobOptions
{
    public const string SectionName = "CatalogueImport:PokemonCards";

    [Required]
    public string GameSlug { get; set; } = string.Empty;

    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    [Range(1, 1000)]
    public int BatchSize { get; set; }

    /// <summary>This many cards of a set are followed, the most valuable first. A card once followed stays, so the list can grow longer.</summary>
    [Range(1, 1000)]
    public int MaximumCardsPerSet { get; set; }

    /// <summary>A set with fewer cards than this above the minimum price gets no list of its own, so none of its cards is followed.</summary>
    [Range(1, 1000)]
    public int MinimumCardsPerSet { get; set; }

    /// <summary>The lowest market price, in United States dollars, at which a card is worth following.</summary>
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal MinimumPriceUnitedStatesDollars { get; set; }

    /// <summary>A new set is taken in this many days after its release, once its prices have settled.</summary>
    [Range(0, 365)]
    public int DaysAfterRelease { get; set; }

    /// <summary>The finishes in the order in which one is the main price of a card. A finish not named comes last.</summary>
    [Required]
    [MinLength(1)]
    public IReadOnlyList<string> FinishOrder { get; set; } = [];
}
