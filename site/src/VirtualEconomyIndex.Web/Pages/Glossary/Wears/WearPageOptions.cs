using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Wears;

/// <summary>The <c>WearPages</c> configuration section: the terms that are a wear of a skin and what their pages show.</summary>
public sealed class WearPageOptions
{
    public const string SectionName = "WearPages";

    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The skin that opens every page, by its slug. It must exist in all wears.</summary>
    [Required]
    public string ExampleItemSlug { get; set; } = string.Empty;

    /// <summary>The picture of the example by the slug of the wear: the catalogue has one picture per skin, Steam has three.</summary>
    public Dictionary<string, string> ExamplePictures { get; } = new(StringComparer.Ordinal);

    /// <summary>The skins of the price table, by slug.</summary>
    public IList<string> ItemSlugs { get; } = [];

    /// <summary>Cheaper skins have no price difference worth telling: a skin counts from this price of its dearest wear on.</summary>
    [Range(0, 1000)]
    public decimal MinimumPrice { get; set; } = 5m;

    /// <summary>With fewer skins than this nothing is told about the usual difference.</summary>
    [Range(1, 1000)]
    public int MinimumSkinCount { get; set; } = 50;

    /// <summary>The categories the page leads to, by path.</summary>
    public IList<string> CategoryPaths { get; } = [];
}
