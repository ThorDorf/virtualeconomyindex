using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.TradingCardSets;

/// <summary>The page of a complete set of cards.</summary>
public sealed class TradingCardSetOptions
{
    public const string SectionName = "TradingCardSets";

    /// <summary>The address of the picture of a card; <c>{0}</c> is the product and <c>{1}</c> the name of the size.</summary>
    [Required]
    public string PictureAddress { get; set; } = string.Empty;

    /// <summary>The width in pixels of every size of a picture, by its name.</summary>
    [MinLength(1)]
    public Dictionary<string, int> PictureWidths { get; } = new(StringComparer.Ordinal);

    /// <summary>A card below this many United States dollars counts as cheap.</summary>
    [Range(typeof(decimal), "0", "1000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal CheapCardMaximumPrice { get; set; }

    /// <summary>The most valuable cards at the top of the page.</summary>
    [Range(1, 5)]
    public int FirstPictureCount { get; set; }

    /// <summary>The other sets at the end of the page.</summary>
    [Range(1, 24)]
    public int OtherSetCount { get; set; }

    /// <summary>Complete sets of reprints, whose cards carry the numbers of the sets they first stood in.</summary>
    public IList<string> CompleteSetsWithOldNumbers { get; } = [];

    /// <summary>The products whose picture the source does not have, as found by asking for each on 24 December 2026.</summary>
    public HashSet<int> ProductsWithoutPicture { get; } = [];
}
