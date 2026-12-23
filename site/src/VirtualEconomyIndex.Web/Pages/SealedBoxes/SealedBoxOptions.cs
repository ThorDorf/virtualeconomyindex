using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.SealedBoxes;

/// <summary>The price lists of sealed boxes by set, such as booster boxes, and what those boxes cost in shops when they came out.</summary>
public sealed class SealedBoxOptions
{
    public const string SectionName = "SealedBoxes";

    /// <summary>The most products read for a list.</summary>
    [Range(1, 500)]
    public int MaximumProductCount { get; set; } = 200;

    /// <summary>The graph of a product has one point for this many days, which keeps the page small.</summary>
    [Range(1, 30)]
    public int DaysPerPoint { get; set; } = 7;

    /// <summary>The kinds of each game by its slug, each under the slug of its category.</summary>
    public Dictionary<string, Dictionary<string, SealedBoxKindOptions>> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>The places the shop prices were read, by the name <see cref="ShopPriceOptions.Source"/> uses.</summary>
    public Dictionary<string, ShopPriceSourceOptions> Sources { get; } = new(StringComparer.Ordinal);

    /// <summary>The slugs of the kinds of a game in their order; empty for a game without.</summary>
    public IReadOnlyList<string> KindsOf(string gameSlug) => Games.TryGetValue(gameSlug, out var kinds)
        ? [.. kinds.OrderBy(kind => kind.Value.SortOrder).Select(kind => kind.Key)]
        : [];
}

/// <summary>One kind of sealed box.</summary>
public sealed class SealedBoxKindOptions
{
    public int SortOrder { get; set; }

    /// <summary>What the products of this kind are called, as a regular expression. The words before it are the set; the groups named <c>version</c> and the words in brackets behind it are the version.</summary>
    [Required]
    public string ProductPattern { get; set; } = string.Empty;

    /// <summary>Products that stand below the list, such as two boxes sold together, as a regular expression. They have no shop price.</summary>
    public string? OtherPattern { get; set; }

    /// <summary>Words in a name that make it another product than the usual one, such as <c>Pokemon Center</c>. It never gets the shop price of the usual one.</summary>
    public IList<string> Versions { get; } = [];

    /// <summary>The shop price of each set.</summary>
    public IList<ShopPriceOptions> ShopPrices { get; } = [];
}

/// <summary>What a box cost in shops when its set came out.</summary>
public sealed class ShopPriceOptions
{
    /// <summary>The set as the catalogue names it.</summary>
    [Required]
    public string Set { get; set; } = string.Empty;

    /// <summary>One of <see cref="SealedBoxKindOptions.Versions"/>, or empty for the usual one.</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>The suggested price in United States dollars.</summary>
    [Range(0.01, 100000)]
    public decimal Price { get; set; }

    /// <summary>A name of <see cref="SealedBoxOptions.Sources"/>.</summary>
    [Required]
    public string Source { get; set; } = string.Empty;
}

/// <summary>Where shop prices were read.</summary>
public sealed class ShopPriceSourceOptions
{
    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Url { get; set; } = string.Empty;
}
