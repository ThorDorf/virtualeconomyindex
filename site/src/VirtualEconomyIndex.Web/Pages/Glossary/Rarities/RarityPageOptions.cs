using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Rarities;

/// <summary>The <c>RarityPage</c> configuration section: the term that explains the colours of a skin and what its page shows.</summary>
public sealed class RarityPageOptions
{
    public const string SectionName = "RarityPage";

    /// <summary>The slug of the glossary term.</summary>
    [Required]
    public string TermSlug { get; set; } = string.Empty;

    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The wear all prices are told in, by the slug of its variants, so that the colours can be compared.</summary>
    [Required]
    public string WearSlug { get; set; } = string.Empty;

    /// <summary>The name of a knife or of gloves begins with this. They share a rarity with rifles, but are a step of their own.</summary>
    [Required]
    public string SpecialItemPrefix { get; set; } = string.Empty;

    /// <summary>With fewer skins than this a colour has no cheapest and most expensive one worth telling.</summary>
    [Range(1, 1000)]
    public int MinimumSkinCount { get; set; } = 10;

    /// <summary>The colours, the most common first.</summary>
    [MinLength(1)]
    public IList<RarityStepOptions> Steps { get; } = [];
}

/// <summary>One colour of the page.</summary>
public sealed class RarityStepOptions
{
    /// <summary>The name of the step in the texts and the styles, for example "mil-spec".</summary>
    [Required]
    public string Key { get; set; } = string.Empty;

    /// <summary>The keys of <c>rarities</c> that belong to it.</summary>
    [MinLength(1)]
    public IList<string> RarityKeys { get; } = [];

    /// <summary>True for the step of the knives and gloves.</summary>
    public bool IsSpecialItem { get; set; }

    /// <summary>The published chance to get this colour from a weapon case, in percent, or null when cases do not hold it.</summary>
    [Range(0, 100)]
    public decimal? CaseOddsPercent { get; set; }

    /// <summary>The well-known skin that stands for it, by slug.</summary>
    [Required]
    public string ExampleItemSlug { get; set; } = string.Empty;

    /// <summary>The page the step leads to.</summary>
    [Required]
    public string Path { get; set; } = string.Empty;
}
